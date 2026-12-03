using LeaveManagement.Data;
using LeaveManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Services;

/// <summary>Result of the SmartReview analysis shown to approvers.</summary>
public record ReviewAdvice(
    string Recommendation,
    int Confidence,
    IReadOnlyList<string> Reasons,
    string SuggestedRemarks);

/// <summary>
/// SmartReview is the application's AI-style decision-support feature.
/// It is a transparent, rule-based scoring engine (no external service) that
/// reads the request, the employee's leave balance and the team calendar, then
/// suggests Approve / Review / Reject together with the reasons behind it.
/// The final decision always stays with the authorised reviewer.
/// </summary>
public class ReviewAssistant
{
    private static readonly string[] SupportingKeywords =
    {
        "medical", "hospital", "surgery", "emergency", "bereavement", "family",
        "checkup", "fever", "dental", "maternity", "paternity", "sick"
    };

    private readonly AppDbContext _db;

    public ReviewAssistant(AppDbContext db) => _db = db;

    public async Task<ReviewAdvice> AdviseLeaveAsync(LeaveRequest request)
    {
        var reasons = new List<string>();
        var score = 55;

        var remaining = await RemainingBalanceAsync(request.EmployeeId, request.LeaveTypeId, request.StartDate.Year);
        if (remaining is null)
        {
            score -= 20;
            reasons.Add($"No {request.LeaveType?.Name ?? "selected"} balance is recorded for {request.StartDate.Year}.");
        }
        else if (remaining.Value - request.Days < 0)
        {
            score -= 45;
            reasons.Add($"Requested {request.Days} day(s) but only {remaining.Value:0.#} day(s) remain for {request.StartDate.Year}.");
        }
        else
        {
            var after = remaining.Value - request.Days;
            reasons.Add($"Balance check passed: {remaining.Value:0.#} day(s) remaining, {after:0.#} after approval.");
            if (after == 0)
            {
                score -= 3;
                reasons.Add("This request consumes the entire remaining balance.");
            }
        }

        var notice = (request.StartDate.Date - DateTime.Today).Days;
        if (notice < 1)
        {
            score -= 10;
            reasons.Add("Filed with less than one day of notice.");
        }
        else if (notice <= 2)
        {
            score -= 6;
            reasons.Add($"Short notice: leave starts in {notice} day(s).");
        }
        else if (notice >= 14)
        {
            score += 5;
            reasons.Add($"Filed {notice} days in advance.");
        }

        var departmentId = await _db.Employees
            .Where(e => e.Id == request.EmployeeId)
            .Select(e => (int?)e.DepartmentId)
            .FirstOrDefaultAsync();

        if (departmentId is not null)
        {
            // Teammates already on approved leave during the same period.
            var teammatesAway = await _db.LeaveRequests.CountAsync(r =>
                r.Id != request.Id &&
                r.Status == RequestStatus.Approved &&
                r.EmployeeId != request.EmployeeId &&
                r.Employee!.DepartmentId == departmentId &&
                r.StartDate <= request.EndDate &&
                r.EndDate >= request.StartDate);

            if (teammatesAway > 0)
            {
                score -= 10 * Math.Min(teammatesAway, 2);
                reasons.Add($"{teammatesAway} teammate(s) in the same department already have approved leave on these dates.");
            }
        }

        var ownClash = await _db.LeaveRequests.AnyAsync(r =>
            r.Id != request.Id &&
            r.EmployeeId == request.EmployeeId &&
            r.Status != RequestStatus.Rejected &&
            r.StartDate <= request.EndDate &&
            r.EndDate >= request.StartDate);

        if (ownClash)
        {
            score -= 30;
            reasons.Add("This employee already has another leave request covering the same dates.");
        }

        if (request.Days > 10)
        {
            score -= 5;
            reasons.Add($"Extended absence of {request.Days} working day(s).");
        }

        var reasonText = request.Reason ?? string.Empty;
        if (reasonText.Length >= 40)
        {
            score += 3;
            reasons.Add("The reason is detailed and specific.");
        }
        else if (reasonText.Length < 15)
        {
            score -= 4;
            reasons.Add("The reason is very brief; consider asking for details.");
        }

        var keyword = SupportingKeywords.FirstOrDefault(k => reasonText.Contains(k, StringComparison.OrdinalIgnoreCase));
        if (keyword is not null)
        {
            score += 6;
            reasons.Add($"The reason mentions \"{keyword}\", which supports the request.");
        }

        return Build(score, reasons, "leave");
    }

    public async Task<ReviewAdvice> AdviseOvertimeAsync(OvertimeRequest request)
    {
        var reasons = new List<string>();
        var score = 58;

        if (request.Hours > 8)
        {
            score -= 12;
            reasons.Add($"{request.Hours:0.#} hours of overtime exceeds the 8-hour daily limit.");
        }
        else if (request.Hours > 4)
        {
            score -= 6;
            reasons.Add($"{request.Hours:0.#} hours is a long overtime block; confirm the workload.");
        }
        else
        {
            reasons.Add($"{request.Hours:0.#} hour(s) is within the usual range.");
        }

        if (request.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            score += 5;
            reasons.Add("Overtime falls on a rest day.");
        }

        var duplicate = await _db.OvertimeRequests.AnyAsync(r =>
            r.Id != request.Id &&
            r.EmployeeId == request.EmployeeId &&
            r.Date.Date == request.Date.Date &&
            r.Status != RequestStatus.Rejected);

        if (duplicate)
        {
            score -= 25;
            reasons.Add("Another overtime request already exists for this employee on the same date.");
        }

        var notice = (request.Date.Date - DateTime.Today).Days;
        if (notice < 0)
        {
            score -= 8;
            reasons.Add("The overtime date is in the past.");
        }
        else if (notice == 0)
        {
            score += 4;
            reasons.Add("Same-day overtime is typical for urgent work.");
        }

        score += ReasonQuality(request.Reason, reasons);
        return Build(score, reasons, "overtime");
    }

    public async Task<ReviewAdvice> AdviseUndertimeAsync(UndertimeRequest request)
    {
        var reasons = new List<string>();
        var score = 58;

        if (request.Hours > 4)
        {
            score -= 10;
            reasons.Add($"{request.Hours:0.#} hours of undertime is a large share of the workday.");
        }
        else
        {
            reasons.Add($"{request.Hours:0.#} hour(s) is a typical undertime request.");
        }

        var duplicate = await _db.UndertimeRequests.AnyAsync(r =>
            r.Id != request.Id &&
            r.EmployeeId == request.EmployeeId &&
            r.Date.Date == request.Date.Date &&
            r.Status != RequestStatus.Rejected);

        if (duplicate)
        {
            score -= 25;
            reasons.Add("Another undertime request already exists for this employee on the same date.");
        }

        var notice = (request.Date.Date - DateTime.Today).Days;
        if (notice < 0)
        {
            score -= 8;
            reasons.Add("The undertime date is in the past.");
        }

        score += ReasonQuality(request.Reason, reasons);
        return Build(score, reasons, "undertime");
    }

    private async Task<decimal?> RemainingBalanceAsync(int employeeId, int leaveTypeId, int year)
    {
        var balance = await _db.LeaveBalances.FirstOrDefaultAsync(b =>
            b.EmployeeId == employeeId && b.LeaveTypeId == leaveTypeId && b.Year == year);

        return balance is null ? null : balance.Entitlement - balance.Used;
    }

    private static int ReasonQuality(string? reason, List<string> reasons)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            reasons.Add("No reason was provided.");
            return -10;
        }

        if (reason.Length >= 40)
        {
            reasons.Add("The reason is documented in detail.");
            return 4;
        }

        if (reason.Length < 15)
        {
            reasons.Add("The reason is brief.");
            return -4;
        }

        return 0;
    }

    private static ReviewAdvice Build(int score, List<string> reasons, string kind)
    {
        score = Math.Clamp(score, 5, 95);

        string recommendation;
        string remarks;

        if (score >= 70)
        {
            recommendation = "Approve";
            remarks = $"Approved. The {kind} request meets the policy checks (confidence {score}%).";
        }
        else if (score >= 45)
        {
            recommendation = "Review";
            remarks = $"Reviewed; please confirm the flagged items before deciding (confidence {score}%).";
        }
        else
        {
            recommendation = "Reject";
            remarks = $"Unable to approve as filed: please address the flagged items (confidence {100 - score}%).";
        }

        return new ReviewAdvice(recommendation, score, reasons, remarks);
    }
}
