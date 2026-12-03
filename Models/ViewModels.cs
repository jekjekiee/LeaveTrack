using System.ComponentModel.DataAnnotations;
using LeaveManagement.Models;

namespace LeaveManagement.ViewModels;

public class RegisterViewModel
{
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

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Username is required.")]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

/// <summary>Used by both the create and edit employee screens.</summary>
public class EmployeeFormViewModel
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

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [Display(Name = "Password")]
    public string? Password { get; set; }

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    [Display(Name = "Confirm Password")]
    public string? ConfirmPassword { get; set; }

    [Display(Name = "Role")]
    public Models.UserRole Role { get; set; } = Models.UserRole.Employee;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class LeaveBalanceRow
{
    public string LeaveType { get; set; } = string.Empty;
    public int Entitlement { get; set; }
    public decimal Used { get; set; }
    public decimal Remaining { get; set; }
    public bool IsPaid { get; set; }
}

public class DashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int Year { get; set; } = DateTime.Today.Year;

    public List<LeaveBalanceRow> Balances { get; set; } = new();
    public List<LeaveRequest> MyLeaveRequests { get; set; } = new();
    public List<OvertimeRequest> MyOvertimeRequests { get; set; } = new();
    public List<UndertimeRequest> MyUndertimeRequests { get; set; } = new();

    public int MyPendingCount { get; set; }
    public int TeamPendingCount { get; set; }
    public int TeamEmployeesCount { get; set; }
    public int PendingLeaveCount { get; set; }
    public int PendingOvertimeCount { get; set; }
    public int PendingUndertimeCount { get; set; }
    public bool CanReview { get; set; }
}

public class AboutViewModel
{
    public string ApplicationName { get; set; } = "LeaveTrack";
    public string Version { get; set; } = "1.0.0";
}
