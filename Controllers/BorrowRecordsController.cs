using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController(InventoryContext context) : Controller
{
    public async Task<IActionResult> Index() => View(await context.BorrowRecords
        .Include(r => r.Borrower).Include(r => r.Equipment).ThenInclude(e => e!.Category)
        .OrderByDescending(r => r.BorrowDate).ThenByDescending(r => r.Id).ToListAsync());

    public async Task<IActionResult> Create()
    {
        await PopulateLists();
        return View(new BorrowRecord { BorrowDate = DateTime.Today, Quantity = 1 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BorrowRecord record)
    {
        var equipment = await context.Equipments.FindAsync(record.EquipmentId);
        if (equipment == null)
            ModelState.AddModelError(nameof(record.EquipmentId), "Select valid equipment.");
        else if (!equipment.IsOperational)
            ModelState.AddModelError(string.Empty, "This equipment is under repair and cannot be borrowed.");
        else if (record.Quantity > equipment.AvailableStock)
            ModelState.AddModelError(nameof(record.Quantity), $"Only {equipment.AvailableStock} unit(s) are currently available.");

        if (!await context.Borrowers.AnyAsync(b => b.Id == record.BorrowerId))
            ModelState.AddModelError(nameof(record.BorrowerId), "Select a valid borrower.");
        if (!ModelState.IsValid)
        {
            await PopulateLists(record.BorrowerId, record.EquipmentId);
            return View(record);
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        equipment!.AvailableStock -= record.Quantity;
        context.BorrowRecords.Add(record);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var record = await context.BorrowRecords.Include(r => r.Equipment).FirstOrDefaultAsync(r => r.Id == id);
        if (record == null) return NotFound();
        if (record.IsReturned)
        {
            TempData["Error"] = "This item has already been returned.";
            return RedirectToAction(nameof(Index));
        }
        if (record.Equipment!.AvailableStock + record.Quantity > record.Equipment.TotalQuantity)
        {
            TempData["Error"] = "Return blocked because restoring this quantity would exceed total inventory.";
            return RedirectToAction(nameof(Index));
        }
        record.Equipment.AvailableStock += record.Quantity;
        record.IsReturned = true;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var record = await context.BorrowRecords.FindAsync(id);
        if (record == null) return NotFound();
        if (!record.IsReturned)
        {
            TempData["Error"] = "Only returned records may be edited. Return or remove an active record first.";
            return RedirectToAction(nameof(Index));
        }
        await PopulateLists(record.BorrowerId, record.EquipmentId);
        return View(record);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BorrowRecord record)
    {
        if (id != record.Id) return NotFound();
        var current = await context.BorrowRecords.FindAsync(id);
        if (current == null) return NotFound();
        if (!current.IsReturned)
        {
            TempData["Error"] = "Only returned records may be edited.";
            return RedirectToAction(nameof(Index));
        }
        if (!ModelState.IsValid)
        {
            await PopulateLists(record.BorrowerId, record.EquipmentId);
            return View(record);
        }
        current.BorrowerId = record.BorrowerId;
        current.EquipmentId = record.EquipmentId;
        current.Quantity = record.Quantity;
        current.BorrowDate = record.BorrowDate;
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var record = await context.BorrowRecords.Include(r => r.Equipment).FirstOrDefaultAsync(r => r.Id == id);
        if (record == null) return NotFound();
        if (!record.IsReturned)
        {
            if (record.Equipment!.AvailableStock + record.Quantity > record.Equipment.TotalQuantity)
            {
                TempData["Error"] = "Cannot remove this active record because its stock restoration would exceed total inventory.";
                return RedirectToAction(nameof(Index));
            }
            record.Equipment.AvailableStock += record.Quantity;
        }
        context.BorrowRecords.Remove(record);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLists(int? borrowerId = null, int? equipmentId = null)
    {
        ViewBag.BorrowerId = new SelectList(await context.Borrowers.OrderBy(b => b.FullName).ToListAsync(), "Id", "FullName", borrowerId);
        ViewBag.EquipmentId = new SelectList(await context.Equipments.OrderBy(e => e.ItemName).ToListAsync(), "Id", "ItemName", equipmentId);
    }
}
