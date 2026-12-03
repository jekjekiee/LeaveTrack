using System.Diagnostics;
using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using LeaveManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db) => _db = db;

    [Authorize]
    public async Task<IActionResult> Index()
    {
        var employeeId = User.GetEmployeeId();
        if (employeeId is null)
        {
            return Challenge();
        }

        var employee = await _db.Employees
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == employeeId.Value);

        if (employee is null)
        {
            return Challenge();
        }

        var year = DateTime.Today.Year;
        var canReview = User.CanReview();

        var balances = await _db.LeaveBalances
            .Include(b => b.LeaveType)
            .Where(b => b.EmployeeId == employee.Id && b.Year == year)
            .OrderBy(b => b.LeaveType!.Name)
            .ToListAsync();

        var model = new DashboardViewModel
        {
            FullName = employee.FullName,
            RoleName = employee.Role.ToString(),
            Department = employee.Department?.Name ?? "Unassigned",
            Year = year,
            CanReview = canReview,
            Balances = balances.Select(b => new LeaveBalanceRow
            {
                LeaveType = b.LeaveType?.Name ?? "Leave",
                Entitlement = (int)b.Entitlement,
                Used = b.Used,
                Remaining = b.Remaining,
                IsPaid = b.LeaveType?.IsPaid ?? true
            }).ToList(),
            MyLeaveRequests = await _db.LeaveRequests
                .Include(r => r.LeaveType)
                .Where(r => r.EmployeeId == employee.Id)
                .OrderByDescending(r => r.FiledAt)
                .Take(5)
                .ToListAsync(),
            MyOvertimeRequests = await _db.OvertimeRequests
                .Where(r => r.EmployeeId == employee.Id)
                .OrderByDescending(r => r.FiledAt)
                .Take(3)
                .ToListAsync(),
            MyUndertimeRequests = await _db.UndertimeRequests
                .Where(r => r.EmployeeId == employee.Id)
                .OrderByDescending(r => r.FiledAt)
                .Take(3)
                .ToListAsync(),
            MyPendingCount =
                await _db.LeaveRequests.CountAsync(r => r.EmployeeId == employee.Id && r.Status == RequestStatus.Pending) +
                await _db.OvertimeRequests.CountAsync(r => r.EmployeeId == employee.Id && r.Status == RequestStatus.Pending) +
                await _db.UndertimeRequests.CountAsync(r => r.EmployeeId == employee.Id && r.Status == RequestStatus.Pending)
        };

        if (canReview)
        {
            model.PendingLeaveCount = await _db.LeaveRequests.CountAsync(r => r.Status == RequestStatus.Pending);
            model.PendingOvertimeCount = await _db.OvertimeRequests.CountAsync(r => r.Status == RequestStatus.Pending);
            model.PendingUndertimeCount = await _db.UndertimeRequests.CountAsync(r => r.Status == RequestStatus.Pending);
            model.TeamPendingCount = model.PendingLeaveCount + model.PendingOvertimeCount + model.PendingUndertimeCount;
            model.TeamEmployeesCount = await _db.Employees.CountAsync(e => e.IsActive);
        }

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult About() => View();

    [AllowAnonymous]
    public IActionResult Contact() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }
}
