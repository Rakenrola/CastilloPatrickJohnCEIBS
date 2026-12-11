using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController(InventoryContext context) : Controller
{
    public async Task<IActionResult> Index(string? searchString, int? categoryId)
    {
        var query = context.Equipments.Include(e => e.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(searchString))
            query = query.Where(e => e.ItemName.Contains(searchString) || e.AssetTag.Contains(searchString));
        if (categoryId.HasValue)
            query = query.Where(e => e.CategoryId == categoryId.Value);

        ViewBag.Categories = new SelectList(await context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", categoryId);
        ViewBag.CurrentSearch = searchString;
        return View(await query.OrderBy(e => e.ItemName).ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        await PopulateCategories();
        return View(new Equipment { DateAcquired = DateTime.Today, IsOperational = true, TotalQuantity = 1, AvailableStock = 1 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Equipment equipment)
    {
        if (equipment.AvailableStock > equipment.TotalQuantity)
            ModelState.AddModelError(nameof(equipment.AvailableStock), "Available stock cannot exceed the total quantity.");
        if (!ModelState.IsValid)
        {
            await PopulateCategories(equipment.CategoryId);
            return View(equipment);
        }
        context.Add(equipment);
        try { await context.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(equipment.AssetTag), "That asset tag is already in use.");
            await PopulateCategories(equipment.CategoryId);
            return View(equipment);
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await context.Equipments.FindAsync(id);
        if (equipment == null) return NotFound();
        await PopulateCategories(equipment.CategoryId);
        return View(equipment);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Equipment equipment)
    {
        if (id != equipment.Id) return NotFound();
        var existing = await context.Equipments.FindAsync(id);
        if (existing == null) return NotFound();

        var outstanding = await context.BorrowRecords
            .Where(r => r.EquipmentId == id && !r.IsReturned)
            .SumAsync(r => (int?)r.Quantity) ?? 0;
        if (equipment.AvailableStock > equipment.TotalQuantity)
            ModelState.AddModelError(nameof(equipment.AvailableStock), "Available stock cannot exceed the total quantity.");
        if (equipment.AvailableStock + outstanding > equipment.TotalQuantity)
            ModelState.AddModelError(nameof(equipment.TotalQuantity), "Total quantity cannot be less than the units currently on loan.");
        if (!ModelState.IsValid)
        {
            await PopulateCategories(equipment.CategoryId);
            return View(equipment);
        }

        context.Entry(existing).CurrentValues.SetValues(equipment);
        try { await context.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(equipment.AssetTag), "That asset tag is already in use.");
            await PopulateCategories(equipment.CategoryId);
            return View(equipment);
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await context.Equipments.Include(e => e.Category).FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await context.Equipments.FirstOrDefaultAsync(e => e.Id == id);
        if (equipment == null) return NotFound();
        if (await context.BorrowRecords.AnyAsync(r => r.EquipmentId == id))
        {
            ModelState.AddModelError(string.Empty, "Cannot delete equipment with borrowing history.");
            await context.Entry(equipment).Reference(e => e.Category).LoadAsync();
            return View("Delete", equipment);
        }
        context.Remove(equipment);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCategories(int? selectedId = null) =>
        ViewBag.Categories = new SelectList(await context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", selectedId);
}
