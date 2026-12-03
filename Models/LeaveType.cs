using System.ComponentModel.DataAnnotations;

namespace LeaveManagement.Models;

public class LeaveType
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Leave type name is required.")]
    [StringLength(60)]
    [Display(Name = "Leave Type")]
    public string Name { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Description { get; set; }

    [Range(0, 365, ErrorMessage = "Default days must be between 0 and 365.")]
    [Display(Name = "Default Days / Year")]
    public int DefaultDays { get; set; }

    [Display(Name = "Paid Leave")]
    public bool IsPaid { get; set; } = true;

    [Display(Name = "Requires Document")]
    public bool RequiresDocument { get; set; }

    public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
}
