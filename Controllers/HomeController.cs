using System.Diagnostics;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    public HomeController(ApplicationDbContext context) => _context = context;

    public async Task<IActionResult> Index()
    {
        ViewBag.EquipmentCount = await _context.Equipments.CountAsync();
        ViewBag.CategoryCount = await _context.Categories.CountAsync();
        ViewBag.BorrowerCount = await _context.Borrowers.CountAsync();
        ViewBag.ActiveLoans = await _context.BorrowRecords.CountAsync(r => !r.IsReturned);
        ViewBag.UnderRepair = await _context.Equipments.CountAsync(e => !e.IsOperational);
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
