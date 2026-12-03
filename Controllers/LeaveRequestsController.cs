using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

[Authorize]
public class LeaveRequestsController : RequestControllerBase<LeaveRequest>
{
    private readonly ReviewService _review;
    private readonly ReviewAssistant _assistant;

    public LeaveRequestsController(AppDbContext db, ReviewService review, ReviewAssistant assistant)
        : base(db)
    {
        _review = review;
        _assistant = assistant;
    }

    protected override IQueryable<LeaveRequest> IncludeIndex(IQueryable<LeaveRequest> query)
        => query.Include(r => r.Employee).ThenInclude(e => e!.Department)
                .Include(r => r.LeaveType)
                .Include(r => r.ReviewedBy);

    protected override IQueryable<LeaveRequest> IncludeDetails(IQueryable<LeaveRequest> query)
        => query.Include(r => r.Employee).ThenInclude(e => e!.Department)
                .Include(r => r.LeaveType)
                .Include(r => r.ReviewedBy);

    protected override IQueryable<LeaveRequest> ApplyOrder(IQueryable<LeaveRequest> query)
        => query.OrderBy(r => r.Status == RequestStatus.Pending ? 0 : 1)
                .ThenByDescending(r => r.StartDate);

    protected override IQueryable<LeaveRequest> ApplyExtraFilters(
        IQueryable<LeaveRequest> query, RequestStatus? status, int? leaveTypeId, int? employeeId)
    {
        if (leaveTypeId is > 0)
        {
            query = query.Where(r => r.LeaveTypeId == leaveTypeId);
        }
        return query;
    }

    protected override async Task PopulateFiltersAsync(RequestStatus? status, int? leaveTypeId, int? employeeId)
    {
        ViewData["LeaveTypeId"] = leaveTypeId;
        ViewData["LeaveTypes"] = new SelectList(
            await Db.LeaveTypes.OrderBy(t => t.Name).ToListAsync(), "Id", "Name", leaveTypeId);
        await base.PopulateFiltersAsync(status, leaveTypeId, employeeId);
    }

    protected override async Task<object?> GetAdviceAsync(LeaveRequest request)
        => await _assistant.AdviseLeaveAsync(request);

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateFormAsync();
        return View(new LeaveRequest
        {
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(1)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LeaveRequest model)
    {
        var me = User.GetEmployeeId()!.Value;
        model.EmployeeId = me;
        model.Days = LeaveCalculator.BusinessDays(model.StartDate, model.EndDate);
        model.FiledAt = DateTime.Now;
        model.Status = RequestStatus.Pending;

        await ValidateBusinessRulesAsync(model);

        if (!ModelState.IsValid)
        {
            await PopulateFormAsync();
            return View(model);
        }

        Db.LeaveRequests.Add(model);
        await Db.SaveChangesAsync();

        TempData["Success"] = $"Leave request #{model.Id} submitted for approval ({model.Days} working day(s)).";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (request, error) = await LoadOwnedPendingAsync(id);
        if (error is not null)
        {
            return error;
        }

        await PopulateFormAsync();
        return View(request);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LeaveRequest model)
    {
        var (existing, error) = await LoadOwnedPendingAsync(id);
        if (error is not null)
        {
            return error;
        }

        model.EmployeeId = existing!.EmployeeId;
        model.Days = LeaveCalculator.BusinessDays(model.StartDate, model.EndDate);

        await ValidateBusinessRulesAsync(model, id);

        if (!ModelState.IsValid)
        {
            await PopulateFormAsync();
            return View(model);
        }

        existing.LeaveTypeId = model.LeaveTypeId;
        existing.StartDate = model.StartDate;
        existing.EndDate = model.EndDate;
        existing.Days = model.Days;
        existing.Reason = model.Reason;
        await Db.SaveChangesAsync();

        TempData["Success"] = $"Leave request #{existing.Id} was updated.";
        return RedirectToAction(nameof(Details), new { id = existing.Id });
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpGet]
    public async Task<IActionResult> Review(int id)
    {
        var request = await Db.LeaveRequests
            .Include(r => r.Employee).ThenInclude(e => e!.Department)
            .Include(r => r.LeaveType)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request is null)
        {
            return NotFound();
        }

        ViewData["Advice"] = await _assistant.AdviseLeaveAsync(request);
        return View(request);
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, bool approve, string? remarks)
    {
        var reviewerId = User.GetEmployeeId()!.Value;
        var result = await _review.ReviewLeaveAsync(id, approve, remarks, reviewerId);

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task ValidateBusinessRulesAsync(LeaveRequest model, int? currentId = null)
    {
        if (model.EndDate.Date < model.StartDate.Date)
        {
            return;
        }

        var overlaps = await Db.LeaveRequests.AnyAsync(r =>
            r.EmployeeId == model.EmployeeId &&
            r.Id != currentId &&
            r.Status != RequestStatus.Rejected &&
            r.StartDate <= model.EndDate &&
            r.EndDate >= model.StartDate);

        if (overlaps)
        {
            ModelState.AddModelError(string.Empty,
                "You already have a leave request that overlaps with these dates.");
        }

        var balance = await Db.LeaveBalances
            .Include(b => b.LeaveType)
            .FirstOrDefaultAsync(b => b.EmployeeId == model.EmployeeId &&
                                      b.LeaveTypeId == model.LeaveTypeId &&
                                      b.Year == model.StartDate.Year);

        if (balance is not null && balance.Entitlement > 0)
        {
            var remaining = balance.Entitlement - balance.Used;
            if (model.Days > remaining)
            {
                ModelState.AddModelError(string.Empty,
                    $"Insufficient {balance.LeaveType?.Name ?? "leave"} balance: {remaining:0.#} day(s) remaining, {model.Days} requested.");
            }
        }
    }

    private async Task PopulateFormAsync()
    {
        ViewData["LeaveTypes"] = await Db.LeaveTypes.OrderBy(t => t.Name).ToListAsync();
        ViewData["Balances"] = await Db.LeaveBalances
            .Include(b => b.LeaveType)
            .Where(b => b.EmployeeId == User.GetEmployeeId() && b.Year == DateTime.Today.Year)
            .ToDictionaryAsync(b => b.LeaveTypeId, b => b.Remaining);
    }
}
