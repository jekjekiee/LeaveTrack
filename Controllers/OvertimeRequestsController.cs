using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

[Authorize]
public class OvertimeRequestsController : RequestControllerBase<OvertimeRequest>
{
    private readonly ReviewService _review;
    private readonly ReviewAssistant _assistant;

    public OvertimeRequestsController(AppDbContext db, ReviewService review, ReviewAssistant assistant)
        : base(db)
    {
        _review = review;
        _assistant = assistant;
    }

    protected override IQueryable<OvertimeRequest> IncludeIndex(IQueryable<OvertimeRequest> query)
        => query.Include(r => r.Employee).ThenInclude(e => e!.Department)
                .Include(r => r.ReviewedBy);

    protected override IQueryable<OvertimeRequest> IncludeDetails(IQueryable<OvertimeRequest> query)
        => query.Include(r => r.Employee).ThenInclude(e => e!.Department)
                .Include(r => r.ReviewedBy);

    protected override IQueryable<OvertimeRequest> ApplyOrder(IQueryable<OvertimeRequest> query)
        => query.OrderBy(r => r.Status == RequestStatus.Pending ? 0 : 1)
                .ThenByDescending(r => r.Date);

    protected override async Task<object?> GetAdviceAsync(OvertimeRequest request)
        => await _assistant.AdviseOvertimeAsync(request);

    [HttpGet]
    public IActionResult Create() => View(new OvertimeRequest { Date = DateTime.Today, Hours = 2 });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OvertimeRequest model)
    {
        model.EmployeeId = User.GetEmployeeId()!.Value;
        model.FiledAt = DateTime.Now;
        model.Status = RequestStatus.Pending;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Db.OvertimeRequests.Add(model);
        await Db.SaveChangesAsync();
        TempData["Success"] = $"Overtime request #{model.Id} submitted for approval.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (request, error) = await LoadOwnedPendingAsync(id);
        return error ?? View(request);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OvertimeRequest model)
    {
        var (existing, error) = await LoadOwnedPendingAsync(id);
        if (error is not null)
        {
            return error;
        }

        model.EmployeeId = existing!.EmployeeId;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        existing.Date = model.Date;
        existing.Hours = model.Hours;
        existing.Reason = model.Reason;
        await Db.SaveChangesAsync();

        TempData["Success"] = $"Overtime request #{existing.Id} was updated.";
        return RedirectToAction(nameof(Details), new { id = existing.Id });
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpGet]
    public async Task<IActionResult> Review(int id)
    {
        var request = await Db.OvertimeRequests
            .Include(r => r.Employee).ThenInclude(e => e!.Department)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request is null)
        {
            return NotFound();
        }

        ViewData["Advice"] = await _assistant.AdviseOvertimeAsync(request);
        return View(request);
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, bool approve, string? remarks)
    {
        var result = await _review.ReviewOvertimeAsync(id, approve, remarks, User.GetEmployeeId()!.Value);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
