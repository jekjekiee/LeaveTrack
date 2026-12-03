using System.ComponentModel.DataAnnotations;

namespace LeaveManagement.Models;

public class OvertimeRequest : IReviewableRequest
{
    public int Id { get; set; }

    [Display(Name = "Employee")]
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Overtime Date")]
    public DateTime Date { get; set; } = DateTime.Today;

    [Range(0.5, 12, ErrorMessage = "Overtime must be between 0.5 and 12 hours.")]
    [Display(Name = "Hours")]
    public decimal Hours { get; set; } = 1;

    [Required(ErrorMessage = "Please state the reason for the overtime.")]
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
}
