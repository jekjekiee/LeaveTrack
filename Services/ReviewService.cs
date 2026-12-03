using LeaveManagement.Data;
using LeaveManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Services;

public record ReviewResult(bool Success, string Message);

/// <summary>
/// Approve / reject logic shared by the MVC controllers and the AJAX API so
/// both entry points apply exactly the same business rules.
/// </summary>
public class ReviewService
{
    private readonly AppDbContext _db;

    public ReviewService(AppDbContext db) => _db = db;

    public async Task<ReviewResult> ReviewLeaveAsync(int id, bool approve, string? remarks, int reviewerId)
    {
        var request = await _db.LeaveRequests
            .Include(r => r.LeaveType)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request is null)
        {
            return new ReviewResult(false, "Leave request not found.");
        }

        if (request.Status != RequestStatus.Pending)
        {
            return new ReviewResult(false, $"This request was already {request.Status.ToString().ToLowerInvariant()}.");
        }

        if (approve)
        {
            var year = request.StartDate.Year;
            var balance = await _db.LeaveBalances.FirstOrDefaultAsync(b =>
                b.EmployeeId == request.EmployeeId &&
                b.LeaveTypeId == request.LeaveTypeId &&
                b.Year == year);

            // A new calendar year may not have credits yet; create them from the
            // leave type default instead of blocking the approver.
            if (balance is null)
            {
                balance = new LeaveBalance
                {
                    EmployeeId = request.EmployeeId,
                    LeaveTypeId = request.LeaveTypeId,
                    Year = year,
                    Entitlement = request.LeaveType?.DefaultDays ?? 0,
                    Used = 0
                };
                _db.LeaveBalances.Add(balance);
            }

            var remaining = balance.Entitlement - balance.Used;
            if (remaining < request.Days)
            {
                return new ReviewResult(false,
                    $"Insufficient balance: {request.Days} day(s) requested but only {remaining:0.#} day(s) remain.");
            }

            balance.Used += request.Days;
        }

        return await ApplyAsync(request, "Leave", approve, remarks, reviewerId);
    }

    public async Task<ReviewResult> ReviewOvertimeAsync(int id, bool approve, string? remarks, int reviewerId)
    {
        var request = await _db.OvertimeRequests.FirstOrDefaultAsync(r => r.Id == id);
        if (request is null)
        {
            return new ReviewResult(false, "Overtime request not found.");
        }

        if (request.Status != RequestStatus.Pending)
        {
            return new ReviewResult(false, $"This request was already {request.Status.ToString().ToLowerInvariant()}.");
        }

        return await ApplyAsync(request, "Overtime", approve, remarks, reviewerId);
    }

    public async Task<ReviewResult> ReviewUndertimeAsync(int id, bool approve, string? remarks, int reviewerId)
    {
        var request = await _db.UndertimeRequests.FirstOrDefaultAsync(r => r.Id == id);
        if (request is null)
        {
            return new ReviewResult(false, "Undertime request not found.");
        }

        if (request.Status != RequestStatus.Pending)
        {
            return new ReviewResult(false, $"This request was already {request.Status.ToString().ToLowerInvariant()}.");
        }

        return await ApplyAsync(request, "Undertime", approve, remarks, reviewerId);
    }

    private async Task<ReviewResult> ApplyAsync(IReviewableRequest request, string kind, bool approve, string? remarks, int reviewerId)
    {
        request.Status = approve ? RequestStatus.Approved : RequestStatus.Rejected;
        request.ReviewedById = reviewerId;
        request.ReviewedAt = DateTime.Now;
        request.ReviewRemarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();

        await _db.SaveChangesAsync();
        return new ReviewResult(true, $"{kind} request #{request.Id} {request.Status.ToString().ToLowerInvariant()}.");
    }
}
