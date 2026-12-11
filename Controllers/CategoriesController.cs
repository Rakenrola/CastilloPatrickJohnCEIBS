using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class CategoriesController(InventoryContext context) : Controller
{
    public async Task<IActionResult> Index() => View(await context.Categories.Include(c => c.Equipments).OrderBy(c => c.Name).ToListAsync());
    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category category)
    {
        if (!ModelState.IsValid) return View(category);
        context.Add(category);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var category = await context.Categories.FindAsync(id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category category)
    {
        if (id != category.Id) return NotFound();
        if (!ModelState.IsValid) return View(category);
        context.Update(category);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var category = await context.Categories.FirstOrDefaultAsync(c => c.Id == id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await context.Categories.Include(c => c.Equipments).FirstOrDefaultAsync(c => c.Id == id);
        if (category == null) return NotFound();
        if (category.Equipments.Count != 0)
        {
            ModelState.AddModelError(string.Empty, "Cannot delete a category while equipment is assigned to it.");
            return View("Delete", category);
        }
        context.Remove(category);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
