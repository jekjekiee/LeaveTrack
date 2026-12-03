using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly AppDbContext _db;

    public ProfileController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var id = User.GetEmployeeId();
        if (id is null)
        {
            return Challenge();
        }

        var employee = await _db.Employees
            .Include(e => e.Department)
            .Include(e => e.LeaveBalances).ThenInclude(b => b.LeaveType)
            .FirstOrDefaultAsync(e => e.Id == id.Value);

        if (employee is null)
        {
            return Challenge();
        }

        return View(employee);
    }
}