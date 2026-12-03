using System.ComponentModel.DataAnnotations;

namespace LeaveManagement.Models;

public class Employee
{
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "Employee No.")]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    /// <summary>Convenience property used by views and authorisation checks (not stored).</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();

    [Required]
    [EmailAddress]
    [StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [StringLength(30)]
    public string? Phone { get; set; }

    [Required]
    [StringLength(80)]
    public string Position { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Date Hired")]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    public Department? Department { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    /// <summary>PBKDF2 hash, never a plain-text password.</summary>
    [Required]
    [StringLength(200)]
    public string PasswordHash { get; set; } = string.Empty;

    [Display(Name = "Role")]
    public UserRole Role { get; set; } = UserRole.Employee;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
    public ICollection<OvertimeRequest> OvertimeRequests { get; set; } = new List<OvertimeRequest>();
    public ICollection<UndertimeRequest> UndertimeRequests { get; set; } = new List<UndertimeRequest>();
    public ICollection<LeaveBalance> LeaveBalances { get; set; } = new List<LeaveBalance>();
}
