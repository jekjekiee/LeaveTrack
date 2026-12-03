using System.Security.Claims;
using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using LeaveManagement.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _hasher;

    public AccountController(AppDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var employee = await _db.Employees
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Username == model.Username);

        // One generic message for both unknown users and wrong passwords so the
        // form does not reveal which usernames exist.
        if (employee is null || !employee.IsActive || !_hasher.Verify(model.Password, employee.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        await SignInAsync(employee, model.RememberMe);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        await PopulateDepartmentsAsync();
        return View(new RegisterViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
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
            HireDate = DateTime.Today,
            DepartmentId = model.DepartmentId,
            Username = model.Username.Trim(),
            PasswordHash = _hasher.Hash(model.Password),
            Role = UserRole.Employee,
            IsActive = true
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();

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

        employee = await _db.Employees.Include(e => e.Department).FirstAsync(e => e.Id == employee.Id);
        await SignInAsync(employee, persistent: false);

        TempData["Success"] = $"Welcome, {employee.FullName}! Your account has been created.";
        return RedirectToAction("Index", "Home");
    }

    private async Task SignInAsync(Employee employee, bool persistent)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, employee.Id.ToString()),
            new(ClaimTypes.Name, employee.FullName),
            new(ClaimTypes.Role, employee.Role.ToString()),
            new("EmployeeCode", employee.EmployeeCode),
            new("Department", employee.Department?.Name ?? string.Empty)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = persistent });
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private async Task PopulateDepartmentsAsync(int? selected = null)
    {
        ViewData["Departments"] = new SelectList(
            await _db.Departments.OrderBy(d => d.Name).ToListAsync(), "Id", "Name", selected);

        ViewData["Positions"] = new SelectList(Positions.All);
    }

    private async Task ValidateUniquenessAsync(RegisterViewModel model)
    {
        if (await _db.Employees.AnyAsync(e => e.EmployeeCode == model.EmployeeCode))
        {
            ModelState.AddModelError(nameof(model.EmployeeCode), "That employee number is already in use.");
        }

        if (await _db.Employees.AnyAsync(e => e.Username == model.Username))
        {
            ModelState.AddModelError(nameof(model.Username), "That username is already taken.");
        }

        if (await _db.Employees.AnyAsync(e => e.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "That email address is already registered.");
        }
    }
}
