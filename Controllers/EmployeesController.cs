using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using LeaveManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

[Authorize(Roles = nameof(UserRole.Admin))]
public class EmployeesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _hasher;

    public EmployeesController(AppDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<IActionResult> Index(string? q, int? departmentId)
    {
        var query = _db.Employees.Include(e => e.Department).AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(e =>
                e.FirstName.Contains(term) ||
                e.LastName.Contains(term) ||
                e.EmployeeCode.Contains(term) ||
                e.Email.Contains(term) ||
                e.Position.Contains(term));
        }

        if (departmentId is not null && departmentId > 0)
        {
            query = query.Where(e => e.DepartmentId == departmentId);
        }

        ViewData["Query"] = q;
        ViewData["DepartmentId"] = departmentId;
        ViewData["Departments"] = new SelectList(
            await _db.Departments.OrderBy(d => d.Name).ToListAsync(), "Id", "Name", departmentId);

        return View(await query.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var employee = await _db.Employees
            .Include(e => e.Department)
            .Include(e => e.LeaveBalances).ThenInclude(b => b.LeaveType)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee is null)
        {
            return NotFound();
        }

        ViewData["LeaveCount"] = await _db.LeaveRequests.CountAsync(r => r.EmployeeId == id);
        ViewData["OvertimeHours"] = await _db.OvertimeRequests
            .Where(r => r.EmployeeId == id && r.Status == RequestStatus.Approved)
            .SumAsync(r => (decimal?)r.Hours) ?? 0m;

        return View(employee);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateDepartmentsAsync();
        return View(new EmployeeFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "A password is required for a new employee.");
        }

        await ValidateUniquenessAsync(model);

        if (!ModelState.IsValid)
        {
            await PopulateDepartmentsAsync(model.DepartmentId);
            return View(model);
        }

        var employee = new Employee
        {
            EmployeeCode = model.EmployeeCode.Trim(),
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Email = model.Email.Trim(),
            Phone = model.Phone?.Trim(),
            Position = model.Position.Trim(),
            HireDate = model.HireDate,
            DepartmentId = model.DepartmentId,
            Username = model.Username.Trim(),
            PasswordHash = _hasher.Hash(model.Password!),
            Role = model.Role,
            IsActive = model.IsActive
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();

        // Give the new employee their yearly leave credits.
        var leaveTypes = await _db.LeaveTypes.Where(t => t.DefaultDays > 0).ToListAsync();
        foreach (var type in leaveTypes)
        {
            _db.LeaveBalances.Add(new LeaveBalance
            {
                EmployeeId = employee.Id,
                LeaveTypeId = type.Id,
                Year = DateTime.Today.Year,
                Entitlement = type.DefaultDays,
                Used = 0
            });
        }
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{employee.FullName} was added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee is null)
        {
            return NotFound();
        }

        await PopulateDepartmentsAsync(employee.DepartmentId);
        return View(new EmployeeFormViewModel
        {
            Id = employee.Id,
            EmployeeCode = employee.EmployeeCode,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Email = employee.Email,
            Phone = employee.Phone,
            Position = employee.Position,
            HireDate = employee.HireDate,
            DepartmentId = employee.DepartmentId,
            Username = employee.Username,
            Role = employee.Role,
            IsActive = employee.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EmployeeFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var employee = await _db.Employees.FindAsync(id);
        if (employee is null)
        {
            return NotFound();
        }

        await ValidateUniquenessAsync(model);

        if (!ModelState.IsValid)
        {
            await PopulateDepartmentsAsync(model.DepartmentId);
            return View(model);
        }

        employee.EmployeeCode = model.EmployeeCode.Trim();
        employee.FirstName = model.FirstName.Trim();
        employee.LastName = model.LastName.Trim();
        employee.Email = model.Email.Trim();
        employee.Phone = model.Phone?.Trim();
        employee.Position = model.Position.Trim();
        employee.HireDate = model.HireDate;
        employee.DepartmentId = model.DepartmentId;
        employee.Username = model.Username.Trim();
        employee.Role = model.Role;
        employee.IsActive = model.IsActive;

        // An empty password field keeps the existing password.
        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            employee.PasswordHash = _hasher.Hash(model.Password);
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"{employee.FullName} was updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var employee = await _db.Employees.Include(e => e.Department).FirstOrDefaultAsync(e => e.Id == id);
        if (employee is null)
        {
            return NotFound();
        }

        return View(employee);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee is null)
        {
            return NotFound();
        }

        if (User.GetEmployeeId() == id)
        {
            TempData["Error"] = "You cannot delete the account you are signed in with.";
            return RedirectToAction(nameof(Index));
        }

        var hasHistory = await _db.LeaveRequests.AnyAsync(r => r.EmployeeId == id)
            || await _db.OvertimeRequests.AnyAsync(r => r.EmployeeId == id)
            || await _db.UndertimeRequests.AnyAsync(r => r.EmployeeId == id);

        if (hasHistory)
        {
            // Keeping the record preserves the audit trail; deactivating still
            // blocks the employee from signing in.
            TempData["Error"] = $"{employee.FullName} has request history and cannot be deleted. Set the account to inactive instead.";
            return RedirectToAction(nameof(Index));
        }

        _db.Employees.Remove(employee);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{employee.FullName} was deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDepartmentsAsync(int? selected = null)
    {
        ViewData["Departments"] = new SelectList(
            await _db.Departments.OrderBy(d => d.Name).ToListAsync(), "Id", "Name", selected);

        ViewData["Positions"] = new SelectList(Positions.All);
    }

    private async Task ValidateUniquenessAsync(EmployeeFormViewModel model)
    {
        if (await _db.Employees.AnyAsync(e => e.EmployeeCode == model.EmployeeCode && e.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.EmployeeCode), "That employee number is already in use.");
        }

        if (await _db.Employees.AnyAsync(e => e.Username == model.Username && e.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Username), "That username is already taken.");
        }

        if (await _db.Employees.AnyAsync(e => e.Email == model.Email && e.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Email), "That email address is already registered.");
        }
    }
}
