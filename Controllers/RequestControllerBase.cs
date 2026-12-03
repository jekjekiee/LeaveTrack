using LeaveManagement.Data;
using LeaveManagement.Services;
using LeaveManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

/// <summary>
/// Shared Index / Details / Delete flow for the three request types. Derived
/// controllers keep the type-specific Create, Edit and Review actions.
/// </summary>
[Authorize]
public abstract class RequestControllerBase<TRequest> : Controller
    where TRequest : class, IReviewableRequest, new()
{
    protected readonly AppDbContext Db;

    protected RequestControllerBase(AppDbContext db) => Db = db;

    protected virtual IQueryable<TRequest> IncludeIndex(IQueryable<TRequest> query) => query;

    protected virtual IQueryable<TRequest> IncludeDetails(IQueryable<TRequest> query) => query;

    protected abstract IQueryable<TRequest> ApplyOrder(IQueryable<TRequest> query);

    protected virtual IQueryable<TRequest> ApplyExtraFilters(
        IQueryable<TRequest> query, RequestStatus? status, int? leaveTypeId, int? employeeId) => query;

    protected virtual Task PopulateFiltersAsync(RequestStatus? status, int? leaveTypeId, int? employeeId)
        => Task.CompletedTask;

    protected virtual Task<object?> GetAdviceAsync(TRequest request) => Task.FromResult<object?>(null);

    public virtual async Task<IActionResult> Index(
        RequestStatus? status = null, int? leaveTypeId = null, int? employeeId = null)
    {
        var me = User.GetEmployeeId();
        if (me is null)
        {
            return Challenge();
        }

        var query = Db.Set<TRequest>().AsQueryable();
        query = IncludeIndex(query);

        if (!User.CanReview())
        {
            query = query.Where(r => r.EmployeeId == me);
        }
        else if (employeeId is > 0)
        {
            query = query.Where(r => r.EmployeeId == employeeId);
        }

        if (status is not null)
        {
            query = query.Where(r => r.Status == status);
        }

        query = ApplyExtraFilters(query, status, leaveTypeId, employeeId);

        ViewData["Statuses"] = new SelectList(Enum.GetValues<RequestStatus>(), status);
        ViewData["Status"] = status;
        ViewData["EmployeeId"] = employeeId;
        ViewData["CanReview"] = User.CanReview();

        if (User.CanReview())
        {
            ViewData["Employees"] = new SelectList(
                await Db.Employees.OrderBy(e => e.LastName).ToListAsync(), "Id", "FullName", employeeId);
        }

        await PopulateFiltersAsync(status, leaveTypeId, employeeId);

        return View(await ApplyOrder(query).ToListAsync());
    }

    public virtual async Task<IActionResult> Details(int id)
    {
        var request = await IncludeDetails(Db.Set<TRequest>())
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request is null)
        {
            return NotFound();
        }

        if (!User.CanReview() && request.EmployeeId != User.GetEmployeeId())
        {
            return Forbid();
        }

        if (request.Status == RequestStatus.Pending && User.CanReview())
        {
            ViewData["Advice"] = await GetAdviceAsync(request);
        }

        ViewData["CanReview"] = User.CanReview();
        return View(request);
    }

    public virtual async Task<IActionResult> Delete(int id)
    {
        var request = await IncludeDetails(Db.Set<TRequest>()).FirstOrDefaultAsync(r => r.Id == id);
        if (request is null)
        {
            return NotFound();
        }

        if (request.EmployeeId != User.GetEmployeeId() || request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Only your own pending requests can be cancelled.";
            return RedirectToAction(nameof(Index));
        }

        return View(request);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public virtual async Task<IActionResult> DeleteConfirmed(int id)
    {
        var request = await Db.Set<TRequest>().FindAsync(id);
        if (request is null)
        {
            return NotFound();
        }

        if (request.EmployeeId != User.GetEmployeeId() || request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Only your own pending requests can be cancelled.";
            return RedirectToAction(nameof(Index));
        }

        Db.Set<TRequest>().Remove(request);
        await Db.SaveChangesAsync();
        TempData["Success"] = $"{typeof(TRequest).Name.Replace("Request", " request")} #{id} was cancelled.";
        return RedirectToAction(nameof(Index));
    }

    protected async Task<(TRequest? Request, IActionResult? Error)> LoadOwnedPendingAsync(int id)
    {
        var request = await Db.Set<TRequest>().FindAsync(id);
        if (request is null)
        {
            return (null, NotFound());
        }

        if (request.EmployeeId != User.GetEmployeeId() || request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Only your own pending requests can be edited.";
            return (null, RedirectToAction(nameof(Index)));
        }

        return (request, null);
    }
}
