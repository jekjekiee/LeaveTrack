using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

public class ReviewInput
{
    public string Type { get; set; } = "leave";
    public int Id { get; set; }
    public bool Approve { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>
/// JSON endpoints used by the AJAX pieces of the UI: the live review queue on
/// the dashboard, inline approve/reject, the SmartReview advice panel, the
/// leave-balance hint and the employee search box.
/// </summary>
[Authorize]
[Route("api")]
public class ApiController : Controller
{
    private readonly AppDbContext _db;
    private readonly ReviewService _review;
    private readonly ReviewAssistant _assistant;

    public ApiController(AppDbContext db, ReviewService review, ReviewAssistant assistant)
    {
        _db = db;
        _review = review;
        _assistant = assistant;
    }

    /// <summary>Pending requests across all three request types (reviewers only).</summary>
    [HttpGet("pending")]
    public async Task<IActionResult> Pending()
    {
        if (!User.CanReview())
        {
            return Forbid();
        }

        var leaves = await _db.LeaveRequests
            .Include(r => r.Employee)
            .Include(r => r.LeaveType)
            .Where(r => r.Status == RequestStatus.Pending)
            .OrderBy(r => r.StartDate)
            .Select(r => new
            {
                id = r.Id,
                type = "leave",
                employee = r.Employee!.FirstName + " " + r.Employee.LastName,
                detail = r.LeaveType!.Name,
                when = r.StartDate.ToString("MMM d") + " – " + r.EndDate.ToString("MMM d, yyyy"),
                quantity = r.Days + " day(s)",
                reason = r.Reason
            })
            .ToListAsync();

        var overtime = await _db.OvertimeRequests
            .Include(r => r.Employee)
            .Where(r => r.Status == RequestStatus.Pending)
            .OrderBy(r => r.Date)
            .Select(r => new
            {
                id = r.Id,
                type = "overtime",
                employee = r.Employee!.FirstName + " " + r.Employee.LastName,
                detail = "Overtime",
                when = r.Date.ToString("MMM d, yyyy"),
                quantity = r.Hours + " hour(s)",
                reason = r.Reason
            })
            .ToListAsync();

        var undertime = await _db.UndertimeRequests
            .Include(r => r.Employee)
            .Where(r => r.Status == RequestStatus.Pending)
            .OrderBy(r => r.Date)
            .Select(r => new
            {
                id = r.Id,
                type = "undertime",
                employee = r.Employee!.FirstName + " " + r.Employee.LastName,
                detail = "Undertime",
                when = r.Date.ToString("MMM d, yyyy"),
                quantity = r.Hours + " hour(s)",
                reason = r.Reason
            })
            .ToListAsync();

        var items = leaves.Concat(overtime).Concat(undertime).ToList();

        return Json(new
        {
            counts = new { leave = leaves.Count, overtime = overtime.Count, undertime = undertime.Count, total = items.Count },
            items
        });
    }

    /// <summary>Inline approval used by the dashboard buttons.</summary>
    [HttpPost("review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review([FromBody] ReviewInput input)
    {
        if (!User.CanReview())
        {
            return Forbid();
        }

        var reviewerId = User.GetEmployeeId()!.Value;

        var result = input.Type switch
        {
            "leave" => await _review.ReviewLeaveAsync(input.Id, input.Approve, input.Remarks, reviewerId),
            "overtime" => await _review.ReviewOvertimeAsync(input.Id, input.Approve, input.Remarks, reviewerId),
            "undertime" => await _review.ReviewUndertimeAsync(input.Id, input.Approve, input.Remarks, reviewerId),
            _ => new ReviewResult(false, "Unknown request type.")
        };

        return Json(new { success = result.Success, message = result.Message });
    }

    /// <summary>SmartReview advice for one request.</summary>
    [HttpGet("advice")]
    public async Task<IActionResult> Advice(string type, int id)
    {
        if (!User.CanReview())
        {
            return Forbid();
        }

        ReviewAdvice? advice = type switch
        {
            "leave" => await _db.LeaveRequests.FirstOrDefaultAsync(r => r.Id == id) is { } leave
                ? await _assistant.AdviseLeaveAsync(leave) : null,
            "overtime" => await _db.OvertimeRequests.FirstOrDefaultAsync(r => r.Id == id) is { } overtime
                ? await _assistant.AdviseOvertimeAsync(overtime) : null,
            "undertime" => await _db.UndertimeRequests.FirstOrDefaultAsync(r => r.Id == id) is { } undertime
                ? await _assistant.AdviseUndertimeAsync(undertime) : null,
            _ => null
        };

        if (advice is null)
        {
            return NotFound(new { message = "Request not found." });
        }

        return Json(new
        {
            recommendation = advice.Recommendation,
            confidence = advice.Confidence,
            reasons = advice.Reasons,
            suggestedRemarks = advice.SuggestedRemarks
        });
    }

    /// <summary>Remaining leave credits for the signed-in employee (used on the leave form).</summary>
    [HttpGet("balance")]
    public async Task<IActionResult> Balance(int leaveTypeId)
    {
        var employeeId = User.GetEmployeeId();
        if (employeeId is null)
        {
            return Unauthorized();
        }

        var year = DateTime.Today.Year;
        var balance = await _db.LeaveBalances
            .Include(b => b.LeaveType)
            .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.LeaveTypeId == leaveTypeId && b.Year == year);

        if (balance is null)
        {
            return Json(new { found = false });
        }

        return Json(new
        {
            found = true,
            entitlement = balance.Entitlement,
            used = balance.Used,
            remaining = balance.Remaining,
            leaveType = balance.LeaveType?.Name
        });
    }

    /// <summary>Live employee search for the admin employee list.</summary>
    [HttpGet("employees")]
    public async Task<IActionResult> Employees(string? q)
    {
        if (!User.IsAdmin())
        {
            return Forbid();
        }

        var query = _db.Employees.Include(e => e.Department).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(e =>
                e.FirstName.Contains(term) ||
                e.LastName.Contains(term) ||
                e.EmployeeCode.Contains(term) ||
                e.Position.Contains(term));
        }

        var results = await query
            .OrderBy(e => e.LastName)
            .Take(8)
            .Select(e => new
            {
                id = e.Id,
                fullName = e.FirstName + " " + e.LastName,
                employeeCode = e.EmployeeCode,
                department = e.Department!.Name,
                position = e.Position,
                isActive = e.IsActive
            })
            .ToListAsync();

        return Json(results);
    }
}
