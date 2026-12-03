using System.ComponentModel.DataAnnotations;
using LeaveManagement.Services;

namespace LeaveManagement.Models;

public class LeaveRequest : IValidatableObject, IReviewableRequest
{
    public int Id { get; set; }

    [Display(Name = "Employee")]
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    [Display(Name = "Leave Type")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a leave type.")]
    public int LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateTime EndDate { get; set; } = DateTime.Today;

    /// <summary>Working days covered by the request (weekends excluded).</summary>
    [Display(Name = "Days")]
    public int Days { get; set; }

    [Required(ErrorMessage = "Please state the reason for your leave.")]
    [StringLength(500, MinimumLength = 10, ErrorMessage = "Reason must be between 10 and 500 characters.")]
    public string Reason { get; set; } = string.Empty;

    [Display(Name = "Status")]
    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    [Display(Name = "Filed On")]
    public DateTime FiledAt { get; set; } = DateTime.Now;

    [Display(Name = "Reviewed By")]
    public int? ReviewedById { get; set; }
    public Employee? ReviewedBy { get; set; }

    [Display(Name = "Reviewed On")]
    public DateTime? ReviewedAt { get; set; }

    [StringLength(300)]
    [Display(Name = "Review Remarks")]
    public string? ReviewRemarks { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate.Date < StartDate.Date)
        {
            yield return new ValidationResult(
                "End date cannot be earlier than the start date.", new[] { nameof(EndDate) });
            yield break;
        }

        // Leave days are counted as business days only, so a weekend-only
        // selection would consume nothing and must be rejected.
        if (LeaveCalculator.BusinessDays(StartDate, EndDate) <= 0)
        {
            yield return new ValidationResult(
                "The selected range contains no working days (weekends are excluded).",
                new[] { nameof(StartDate), nameof(EndDate) });
        }
    }
}
