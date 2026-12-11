using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowersController(InventoryContext context) : Controller
{
    public async Task<IActionResult> Index() => View(await context.Borrowers.Include(b => b.BorrowRecords).OrderBy(b => b.FullName).ToListAsync());
    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Borrower borrower)
    {
        if (!ModelState.IsValid) return View(borrower);
        context.Add(borrower);
        try { await context.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(borrower.IdNumber), "That borrower ID number is already registered.");
            return View(borrower);
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await context.Borrowers.FindAsync(id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Borrower borrower)
    {
        if (id != borrower.Id) return NotFound();
        if (!ModelState.IsValid) return View(borrower);
        context.Update(borrower);
        try { await context.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(borrower.IdNumber), "That borrower ID number is already registered.");
            return View(borrower);
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await context.Borrowers.FirstOrDefaultAsync(b => b.Id == id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var borrower = await context.Borrowers.Include(b => b.BorrowRecords).FirstOrDefaultAsync(b => b.Id == id);
        if (borrower == null) return NotFound();
        if (borrower.BorrowRecords.Count != 0)
        {
            ModelState.AddModelError(string.Empty, "Cannot delete a borrower with borrowing history.");
            return View("Delete", borrower);
        }
        context.Remove(borrower);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
