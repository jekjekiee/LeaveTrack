using System.ComponentModel.DataAnnotations;
using LeaveManagement.Services;

namespace LeaveManagement.Models;

public class UndertimeRequest : IValidatableObject, IReviewableRequest
{
    public int Id { get; set; }

    [Display(Name = "Employee")]
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Undertime Date")]
    public DateTime Date { get; set; } = DateTime.Today;

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "From")]
    public TimeSpan FromTime { get; set; } = new(16, 0, 0);

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "To")]
    public TimeSpan ToTime { get; set; } = new(17, 0, 0);

    /// <summary>Hours of work missed, calculated from the requested time range.</summary>
    [Display(Name = "Hours")]
    public decimal Hours { get; set; }

    [Required(ErrorMessage = "Please state the reason for the undertime.")]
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
        if (ToTime <= FromTime)
        {
            yield return new ValidationResult(
                "The end time must be later than the start time.", new[] { nameof(ToTime) });
            yield break;
        }

        if ((ToTime - FromTime).TotalHours > 8)
        {
            yield return new ValidationResult(
                "Undertime cannot exceed 8 hours in a single request.", new[] { nameof(ToTime) });
        }
    }
}
