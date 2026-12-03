using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

[Authorize]
public class UndertimeRequestsController : RequestControllerBase<UndertimeRequest>
{
    private readonly ReviewService _review;
    private readonly ReviewAssistant _assistant;

    public UndertimeRequestsController(AppDbContext db, ReviewService review, ReviewAssistant assistant)
        : base(db)
    {
        _review = review;
        _assistant = assistant;
    }

    protected override IQueryable<UndertimeRequest> IncludeIndex(IQueryable<UndertimeRequest> query)
        => query.Include(r => r.Employee).ThenInclude(e => e!.Department)
                .Include(r => r.ReviewedBy);

    protected override IQueryable<UndertimeRequest> IncludeDetails(IQueryable<UndertimeRequest> query)
        => query.Include(r => r.Employee).ThenInclude(e => e!.Department)
                .Include(r => r.ReviewedBy);

    protected override IQueryable<UndertimeRequest> ApplyOrder(IQueryable<UndertimeRequest> query)
        => query.OrderBy(r => r.Status == RequestStatus.Pending ? 0 : 1)
                .ThenByDescending(r => r.Date);

    protected override async Task<object?> GetAdviceAsync(UndertimeRequest request)
        => await _assistant.AdviseUndertimeAsync(request);

    [HttpGet]
    public IActionResult Create() => View(new UndertimeRequest { Date = DateTime.Today });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UndertimeRequest model)
    {
        model.EmployeeId = User.GetEmployeeId()!.Value;
        model.FiledAt = DateTime.Now;
        model.Status = RequestStatus.Pending;
        model.Hours = LeaveCalculator.HoursBetween(model.FromTime, model.ToTime);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Db.UndertimeRequests.Add(model);
        await Db.SaveChangesAsync();
        TempData["Success"] = $"Undertime request #{model.Id} submitted for approval.";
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
    public async Task<IActionResult> Edit(int id, UndertimeRequest model)
    {
        var (existing, error) = await LoadOwnedPendingAsync(id);
        if (error is not null)
        {
            return error;
        }

        model.EmployeeId = existing!.EmployeeId;
        model.Hours = LeaveCalculator.HoursBetween(model.FromTime, model.ToTime);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        existing.Date = model.Date;
        existing.FromTime = model.FromTime;
        existing.ToTime = model.ToTime;
        existing.Hours = model.Hours;
        existing.Reason = model.Reason;
        await Db.SaveChangesAsync();

        TempData["Success"] = $"Undertime request #{existing.Id} was updated.";
        return RedirectToAction(nameof(Details), new { id = existing.Id });
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpGet]
    public async Task<IActionResult> Review(int id)
    {
        var request = await Db.UndertimeRequests
            .Include(r => r.Employee).ThenInclude(e => e!.Department)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request is null)
        {
            return NotFound();
        }

        ViewData["Advice"] = await _assistant.AdviseUndertimeAsync(request);
        return View(request);
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, bool approve, string? remarks)
    {
        var result = await _review.ReviewUndertimeAsync(id, approve, remarks, User.GetEmployeeId()!.Value);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
