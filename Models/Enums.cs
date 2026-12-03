namespace LeaveManagement.Models;

/// <summary>Lifecycle of every request (leave, overtime, undertime).</summary>
public enum RequestStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

/// <summary>Authorisation level of an employee account.</summary>
public enum UserRole
{
    Employee = 0,
    Manager = 1,
    Admin = 2
}
