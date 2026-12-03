using System.ComponentModel.DataAnnotations;

namespace LeaveManagement.Models;

/// <summary>Yearly leave credits per employee and leave type.</summary>
public class LeaveBalance
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public int LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }

    [Display(Name = "Year")]
    public int Year { get; set; } = DateTime.Today.Year;

    [Range(0, 365)]
    public decimal Entitlement { get; set; }

    [Range(0, 365)]
    public decimal Used { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal Remaining => Entitlement - Used;
}
