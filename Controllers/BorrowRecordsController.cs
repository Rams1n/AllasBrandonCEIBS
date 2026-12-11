using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController : Controller
{
    private readonly ApplicationDbContext _context;
    public BorrowRecordsController(ApplicationDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? status)
    {
        var query = _context.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment)
            .AsQueryable();

        if (status == "active") query = query.Where(r => !r.IsReturned);
        else if (status == "returned") query = query.Where(r => r.IsReturned);

        ViewData["Status"] = status;
        return View(await query.OrderByDescending(r => r.Id).ToListAsync());
    }

    public async Task<IActionResult> Create(int? equipmentId)
    {
        await LoadLists(null, equipmentId);
        return View(new BorrowRecord { EquipmentId = equipmentId ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("BorrowerId,EquipmentId,Quantity")] BorrowRecord record)
    {
        var equipment = await _context.Equipments.FindAsync(record.EquipmentId);
        var borrower = await _context.Borrowers.FindAsync(record.BorrowerId);

        if (borrower == null) ModelState.AddModelError("BorrowerId", "Please select a borrower.");
        if (equipment == null) ModelState.AddModelError("EquipmentId", "Please select equipment.");

        if (equipment != null)
        {
            // Rule 1: block borrowing if not operational or not enough stock
            if (!equipment.IsOperational)
                ModelState.AddModelError("EquipmentId",
                    $"{equipment.ItemName} is under repair and cannot be borrowed.");
            else if (equipment.AvailableStock < record.Quantity)
                ModelState.AddModelError("Quantity",
                    $"Insufficient stock. Only {equipment.AvailableStock} unit(s) of {equipment.ItemName} available.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLists(record.BorrowerId, record.EquipmentId);
            return View(record);
        }

        // Rule 2: deduct stock on borrow
        equipment!.AvailableStock -= record.Quantity;
        record.BorrowDate = DateTime.Now;
        record.IsReturned = false;

        _context.BorrowRecords.Add(record);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Borrowed {record.Quantity} x {equipment.ItemName}. Remaining stock: {equipment.AvailableStock}.";
        return RedirectToAction(nameof(Index));
    }

    // Rule 2: restore stock on return
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var record = await _context.BorrowRecords.Include(r => r.Equipment).FirstOrDefaultAsync(r => r.Id == id);
        if (record == null) return NotFound();

        if (record.IsReturned)
        {
            TempData["Error"] = "This item was already returned.";
            return RedirectToAction(nameof(Index));
        }

        record.IsReturned = true;
        record.Equipment!.AvailableStock = Math.Min(
            record.Equipment.AvailableStock + record.Quantity,
            record.Equipment.TotalQuantity);

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Returned {record.Quantity} x {record.Equipment.ItemName}. Stock restored to {record.Equipment.AvailableStock}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLists(int? borrowerId, int? equipmentId)
    {
        ViewData["BorrowerId"] = new SelectList(
            await _context.Borrowers.OrderBy(b => b.FullName).ToListAsync(),
            "Id", "FullName", borrowerId);

        var equipments = await _context.Equipments.OrderBy(e => e.ItemName).ToListAsync();
        ViewData["EquipmentId"] = new SelectList(
            equipments.Select(e => new
            {
                e.Id,
                Label = $"{e.AssetTag} - {e.ItemName} (Available: {e.AvailableStock}{(e.IsOperational ? "" : ", Under Repair")})"
            }),
            "Id", "Label", equipmentId);
    }
}
