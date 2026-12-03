using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LeaveManagement.Tests;

public class ReviewServiceTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static async Task SeedAsync(AppDbContext db)
    {
        var department = new Department { Name = "IT", Code = "IT" };
        db.Departments.Add(department);

        var leaveType = new LeaveType { Name = "Vacation", DefaultDays = 10, IsPaid = true };
        db.LeaveTypes.Add(leaveType);

        var employee = new Employee
        {
            EmployeeCode = "E1", FirstName = "Juan", LastName = "Dela Cruz",
            Email = "juan@test.com", Position = "Developer", Department = department,
            Username = "juan", PasswordHash = "x", Role = UserRole.Employee
        };
        db.Employees.Add(employee);

        var reviewer = new Employee
        {
            EmployeeCode = "E2", FirstName = "Maria", LastName = "Santos",
            Email = "maria@test.com", Position = "Manager", Department = department,
            Username = "maria", PasswordHash = "x", Role = UserRole.Manager
        };
        db.Employees.Add(reviewer);
        await db.SaveChangesAsync();

        db.LeaveBalances.Add(new LeaveBalance
        {
            EmployeeId = employee.Id, LeaveTypeId = leaveType.Id,
            Year = DateTime.Today.Year, Entitlement = 10, Used = 0
        });

        db.LeaveRequests.Add(new LeaveRequest
        {
            EmployeeId = employee.Id, LeaveTypeId = leaveType.Id,
            StartDate = DateTime.Today.AddDays(5),
            EndDate = DateTime.Today.AddDays(7),
            Days = 3, Reason = "Family trip", Status = RequestStatus.Pending
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task ApproveLeave_DeductsBalance()
    {
        using var db = CreateContext();
        await SeedAsync(db);
        var service = new ReviewService(db);

        var request = await db.LeaveRequests.FirstAsync();
        var reviewerId = (await db.Employees.FirstAsync(e => e.Role == UserRole.Manager)).Id;

        var result = await service.ReviewLeaveAsync(request.Id, true, "Approved", reviewerId);
        Assert.True(result.Success);

        var balance = await db.LeaveBalances.FirstAsync();
        Assert.Equal(3m, balance.Used);
        Assert.Equal(RequestStatus.Approved, (await db.LeaveRequests.FirstAsync()).Status);
    }

    [Fact]
    public async Task ApproveLeave_InsufficientBalance_Fails()
    {
        using var db = CreateContext();
        await SeedAsync(db);
        var service = new ReviewService(db);

        var request = await db.LeaveRequests.FirstAsync();
        request.Days = 20;
        await db.SaveChangesAsync();

        var reviewerId = (await db.Employees.FirstAsync(e => e.Role == UserRole.Manager)).Id;
        var result = await service.ReviewLeaveAsync(request.Id, true, null, reviewerId);
        Assert.False(result.Success);
        Assert.Contains("Insufficient", result.Message);
    }

    [Fact]
    public async Task ReviewLeave_AlreadyProcessed_Fails()
    {
        using var db = CreateContext();
        await SeedAsync(db);
        var service = new ReviewService(db);
        var request = await db.LeaveRequests.FirstAsync();
        var reviewerId = (await db.Employees.FirstAsync(e => e.Role == UserRole.Manager)).Id;

        await service.ReviewLeaveAsync(request.Id, true, "ok", reviewerId);
        var second = await service.ReviewLeaveAsync(request.Id, false, "no", reviewerId);
        Assert.False(second.Success);
    }

    [Fact]
    public async Task ApproveOvertime_UpdatesStatus()
    {
        using var db = CreateContext();
        var department = new Department { Name = "IT", Code = "IT" };
        db.Departments.Add(department);
        var employee = new Employee { EmployeeCode = "E1", FirstName = "Juan", LastName = "Dela Cruz", Email = "j@t.com", Position = "Dev", Department = department, Username = "juan", PasswordHash = "x", Role = UserRole.Employee };
        var reviewer = new Employee { EmployeeCode = "E2", FirstName = "Maria", LastName = "Santos", Email = "m@t.com", Position = "Mgr", Department = department, Username = "maria", PasswordHash = "x", Role = UserRole.Manager };
        db.Employees.AddRange(employee, reviewer);
        db.OvertimeRequests.Add(new OvertimeRequest { EmployeeId = employee.Id, Date = DateTime.Today, Hours = 2, Reason = "Release work", Status = RequestStatus.Pending });
        await db.SaveChangesAsync();

        var service = new ReviewService(db);
        var result = await service.ReviewOvertimeAsync(db.OvertimeRequests.First().Id, true, "ok", reviewer.Id);
        Assert.True(result.Success);
        Assert.Equal(RequestStatus.Approved, db.OvertimeRequests.First().Status);
    }
}
