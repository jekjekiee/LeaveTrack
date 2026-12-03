using LeaveManagement.Data;
using LeaveManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

[Authorize(Roles = nameof(UserRole.Admin))]
public class DepartmentsController : Controller
{
    private readonly AppDbContext _db;

    public DepartmentsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var departments = await _db.Departments
            .Include(d => d.Employees)
            .OrderBy(d => d.Name)
            .ToListAsync();

        return View(departments);
    }

    public IActionResult Create() => View(new Department());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Department department)
    {
        if (await _db.Departments.AnyAsync(d => d.Code == department.Code || d.Name == department.Name))
        {
            ModelState.AddModelError(string.Empty, "A department with the same name or code already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(department);
        }

        _db.Departments.Add(department);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{department.Name} was added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var department = await _db.Departments.FindAsync(id);
        return department is null ? NotFound() : View(department);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Department department)
    {
        if (id != department.Id)
        {
            return BadRequest();
        }

        var existing = await _db.Departments.FindAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        if (await _db.Departments.AnyAsync(d => d.Id != id && (d.Code == department.Code || d.Name == department.Name)))
        {
            ModelState.AddModelError(string.Empty, "A department with the same name or code already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(department);
        }

        existing.Name = department.Name;
        existing.Code = department.Code;
        existing.Description = department.Description;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{existing.Name} was updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var department = await _db.Departments
            .Include(d => d.Employees)
            .FirstOrDefaultAsync(d => d.Id == id);

        return department is null ? NotFound() : View(department);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var department = await _db.Departments.Include(d => d.Employees).FirstOrDefaultAsync(d => d.Id == id);
        if (department is null)
        {
            return NotFound();
        }

        if (department.Employees.Any())
        {
            TempData["Error"] = $"{department.Name} still has {department.Employees.Count} employee(s) assigned. Reassign them first.";
            return RedirectToAction(nameof(Index));
        }

        _db.Departments.Remove(department);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{department.Name} was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
