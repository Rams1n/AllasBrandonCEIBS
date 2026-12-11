using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowersController : Controller
{
    private readonly ApplicationDbContext _context;
    public BorrowersController(ApplicationDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Borrowers.Include(b => b.BorrowRecords).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(b => b.FullName.Contains(s) || b.IdNumber.Contains(s));
        }
        ViewData["Search"] = search;
        return View(await query.OrderBy(b => b.FullName).ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords).ThenInclude(r => r.Equipment)
            .FirstOrDefaultAsync(b => b.Id == id);
        return borrower == null ? NotFound() : View(borrower);
    }

    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FullName,IdNumber")] Borrower borrower)
    {
        if (await _context.Borrowers.AnyAsync(b => b.IdNumber == borrower.IdNumber))
            ModelState.AddModelError("IdNumber", "This ID number is already registered.");

        if (!ModelState.IsValid) return View(borrower);

        _context.Add(borrower);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Borrower registered.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await _context.Borrowers.FindAsync(id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,IdNumber")] Borrower borrower)
    {
        if (id != borrower.Id) return NotFound();
        if (await _context.Borrowers.AnyAsync(b => b.IdNumber == borrower.IdNumber && b.Id != id))
            ModelState.AddModelError("IdNumber", "This ID number is already registered.");

        if (!ModelState.IsValid) return View(borrower);

        _context.Update(borrower);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Borrower updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await _context.Borrowers.Include(b => b.BorrowRecords).FirstOrDefaultAsync(b => b.Id == id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var borrower = await _context.Borrowers.Include(b => b.BorrowRecords).FirstOrDefaultAsync(b => b.Id == id);
        if (borrower == null) return NotFound();

        if (borrower.BorrowRecords.Any(r => !r.IsReturned))
        {
            TempData["Error"] = "Cannot delete a borrower who still has unreturned items.";
            return RedirectToAction(nameof(Index));
        }

        // Remove returned history first so the delete does not violate the FK.
        _context.BorrowRecords.RemoveRange(borrower.BorrowRecords);
        _context.Borrowers.Remove(borrower);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Borrower deleted.";
        return RedirectToAction(nameof(Index));
    }
}
