using LeaveManagement.Data;
using LeaveManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

[Authorize(Roles = nameof(UserRole.Admin))]
public class LeaveTypesController : Controller
{
    private readonly AppDbContext _db;

    public LeaveTypesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var types = await _db.LeaveTypes
            .OrderBy(t => t.Name)
            .ToListAsync();

        ViewData["Usage"] = await _db.LeaveRequests
            .GroupBy(r => r.LeaveTypeId)
            .Select(g => new { LeaveTypeId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.LeaveTypeId, x => x.Count);

        return View(types);
    }

    public IActionResult Create() => View(new LeaveType());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LeaveType leaveType)
    {
        if (await _db.LeaveTypes.AnyAsync(t => t.Name == leaveType.Name))
        {
            ModelState.AddModelError(nameof(leaveType.Name), "A leave type with that name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(leaveType);
        }

        _db.LeaveTypes.Add(leaveType);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{leaveType.Name} was added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var leaveType = await _db.LeaveTypes.FindAsync(id);
        return leaveType is null ? NotFound() : View(leaveType);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LeaveType leaveType)
    {
        if (id != leaveType.Id)
        {
            return BadRequest();
        }

        var existing = await _db.LeaveTypes.FindAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        if (await _db.LeaveTypes.AnyAsync(t => t.Id != id && t.Name == leaveType.Name))
        {
            ModelState.AddModelError(nameof(leaveType.Name), "A leave type with that name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(leaveType);
        }

        existing.Name = leaveType.Name;
        existing.Description = leaveType.Description;
        existing.DefaultDays = leaveType.DefaultDays;
        existing.IsPaid = leaveType.IsPaid;
        existing.RequiresDocument = leaveType.RequiresDocument;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{existing.Name} was updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var leaveType = await _db.LeaveTypes.FindAsync(id);
        if (leaveType is null)
        {
            return NotFound();
        }

        ViewData["RequestCount"] = await _db.LeaveRequests.CountAsync(r => r.LeaveTypeId == id);
        return View(leaveType);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var leaveType = await _db.LeaveTypes.FindAsync(id);
        if (leaveType is null)
        {
            return NotFound();
        }

        if (await _db.LeaveRequests.AnyAsync(r => r.LeaveTypeId == id))
        {
            TempData["Error"] = $"{leaveType.Name} is used by existing requests and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _db.LeaveTypes.Remove(leaveType);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{leaveType.Name} was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
