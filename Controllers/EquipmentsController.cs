using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    public EquipmentsController(ApplicationDbContext context) => _context = context;

    private async Task LoadCategories(int? selected = null) =>
        ViewData["CategoryId"] = new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", selected);

    // READ + SEARCH/FILTER (server-side, LINQ)
    public async Task<IActionResult> Index(string? search, int? categoryId)
    {
        var query = _context.Equipments.Include(e => e.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(e => e.ItemName.Contains(s) || e.AssetTag.Contains(s));
        }

        if (categoryId.HasValue)
            query = query.Where(e => e.CategoryId == categoryId.Value);

        ViewData["Search"] = search;
        ViewData["SelectedCategory"] = categoryId;
        await LoadCategories(categoryId);

        return View(await query.OrderBy(e => e.AssetTag).ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .Include(e => e.BorrowRecords).ThenInclude(r => r.Borrower)
            .FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    // CREATE
    public async Task<IActionResult> Create()
    {
        await LoadCategories();
        return View(new Equipment());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,AvailableStock,DateAcquired,IsOperational")] Equipment equipment)
    {
        await ValidateEquipment(equipment);

        if (!ModelState.IsValid)
        {
            await LoadCategories(equipment.CategoryId);
            return View(equipment);
        }

        _context.Add(equipment);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Equipment added.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await _context.Equipments.FindAsync(id);
        if (equipment == null) return NotFound();
        await LoadCategories(equipment.CategoryId);
        return View(equipment);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,AvailableStock,DateAcquired,IsOperational")] Equipment equipment)
    {
        if (id != equipment.Id) return NotFound();
        await ValidateEquipment(equipment);

        if (!ModelState.IsValid)
        {
            await LoadCategories(equipment.CategoryId);
            return View(equipment);
        }

        _context.Update(equipment);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Equipment updated.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await _context.Equipments.Include(e => e.Category)
            .Include(e => e.BorrowRecords).FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await _context.Equipments.Include(e => e.BorrowRecords).FirstOrDefaultAsync(e => e.Id == id);
        if (equipment == null) return NotFound();

        if (equipment.BorrowRecords.Any(r => !r.IsReturned))
        {
            TempData["Error"] = "Cannot delete equipment that is currently borrowed.";
            return RedirectToAction(nameof(Index));
        }

        _context.BorrowRecords.RemoveRange(equipment.BorrowRecords);
        _context.Equipments.Remove(equipment);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Equipment deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateEquipment(Equipment equipment)
    {
        if (equipment.AvailableStock > equipment.TotalQuantity)
            ModelState.AddModelError("AvailableStock", "Available stock cannot exceed total quantity.");

        if (await _context.Equipments.AnyAsync(e => e.AssetTag == equipment.AssetTag && e.Id != equipment.Id))
            ModelState.AddModelError("AssetTag", "This asset tag already exists.");

        if (!await _context.Categories.AnyAsync(c => c.Id == equipment.CategoryId))
            ModelState.AddModelError("CategoryId", "Please select a valid category.");
    }
}
