using LTW09.Data;
using LTW09.Models;
using LTW09.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LTW09.Controllers;

[Authorize(Roles = "Admin,Manager,Nhân viên")]
public class AdminCategoriesController(FlowerShopDbContext db, ILogger<AdminCategoriesController> logger) : Controller
{
    // GET: /AdminCategories
    public async Task<IActionResult> Index()
    {
        var categories = await db.Categories.AsNoTracking()
            .Select(c => new
            {
                Category = c,
                ProductCount = db.Products.Count(p => p.CategoryId == c.CategoryId),
                ActiveProductCount = db.Products.Count(p => p.CategoryId == c.CategoryId && p.IsActive)
            })
            .OrderByDescending(x => x.Category.CategoryId)
            .ToListAsync();

        ViewBag.CategoryStats = categories.ToDictionary(
            x => x.Category.CategoryId,
            x => (Total: x.ProductCount, Active: x.ActiveProductCount));

        return View(categories.Select(x => x.Category).ToList());
    }

    // GET: /AdminCategories/Create
    public IActionResult Create()
    {
        return View(new CategoryFormViewModel());
    }

    // POST: /AdminCategories/Create
    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        await ValidateCategoryAsync(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var category = new Category
        {
            Name = model.Name.Trim(),
            Slug = model.Slug.Trim().ToLowerInvariant(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync();

        logger.LogInformation("Người dùng {User} đã tạo danh mục mới: {Name} (ID: {Id})",
            User?.Identity?.Name ?? "N/A", category.Name, category.CategoryId);

        if (TempData != null) TempData["Success"] = $"Đã tạo thành công danh mục \"{category.Name}\".";
        return RedirectToAction(nameof(Index));
    }

    // GET: /AdminCategories/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        return View(new CategoryFormViewModel
        {
            CategoryId = category.CategoryId,
            Name = category.Name,
            Slug = category.Slug,
            Description = category.Description,
            IsActive = category.IsActive
        });
    }

    // POST: /AdminCategories/Edit/5
    [HttpPost]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        if (id != model.CategoryId) return BadRequest();

        await ValidateCategoryAsync(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var category = await db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        category.Name = model.Name.Trim();
        category.Slug = model.Slug.Trim().ToLowerInvariant();
        category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        category.IsActive = model.IsActive;

        await db.SaveChangesAsync();

        logger.LogInformation("Người dùng {User} đã cập nhật danh mục: {Name} (ID: {Id})",
            User?.Identity?.Name ?? "N/A", category.Name, category.CategoryId);

        if (TempData != null) TempData["Success"] = $"Đã cập nhật danh mục \"{category.Name}\".";
        return RedirectToAction(nameof(Index));
    }

    // GET: /AdminCategories/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == id);
        if (category == null) return NotFound();

        var productCount = await db.Products.CountAsync(p => p.CategoryId == id);
        ViewBag.ProductCount = productCount;

        return View(category);
    }

    // POST: /AdminCategories/Delete/5
    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        var productCount = await db.Products.CountAsync(p => p.CategoryId == id);
        if (productCount > 0)
        {
            // Bảo vệ toàn vẹn: Không xóa cứng nếu đang có sản phẩm liên kết
            category.IsActive = false;
            await db.SaveChangesAsync();

            logger.LogInformation("Người dùng {User} đã ẩn danh mục có {Count} sản phẩm: {Name} (ID: {Id})",
                User?.Identity?.Name ?? "N/A", productCount, category.Name, category.CategoryId);

            if (TempData != null) TempData["Success"] = $"Danh mục \"{category.Name}\" đang có {productCount} sản phẩm nên đã được chuyển sang trạng thái ẨN để đảm bảo toàn vẹn dữ liệu.";
            return RedirectToAction(nameof(Index));
        }

        // Không có sản phẩm liên kết, cho phép xóa
        db.Categories.Remove(category);
        await db.SaveChangesAsync();

        logger.LogInformation("Người dùng {User} đã xóa vĩnh viễn danh mục trống: {Name} (ID: {Id})",
            User?.Identity?.Name ?? "N/A", category.Name, category.CategoryId);

        if (TempData != null) TempData["Success"] = $"Đã xóa danh mục \"{category.Name}\".";
        return RedirectToAction(nameof(Index));
    }

    // POST: /AdminCategories/ToggleStatus/5
    [HttpPost]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        category.IsActive = !category.IsActive;
        await db.SaveChangesAsync();

        logger.LogInformation("Người dùng {User} đã chuyển trạng thái danh mục {Name} (ID: {Id}) sang {Status}",
            User?.Identity?.Name ?? "N/A", category.Name, category.CategoryId, category.IsActive ? "Kích hoạt" : "Ẩn");

        if (TempData != null) TempData["Success"] = $"Đã chuyển danh mục \"{category.Name}\" sang trạng thái {(category.IsActive ? "KÍCH HOẠT" : "ẨN")}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateCategoryAsync(CategoryFormViewModel model)
    {
        var nameLower = model.Name.Trim().ToLowerInvariant();
        var slugLower = model.Slug.Trim().ToLowerInvariant();

        if (await db.Categories.AnyAsync(c => c.Name.ToLower() == nameLower && c.CategoryId != model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.Name), "Tên danh mục này đã tồn tại.");
        }

        if (await db.Categories.AnyAsync(c => c.Slug.ToLower() == slugLower && c.CategoryId != model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.Slug), "Slug này đã được sử dụng. Vui lòng chọn slug khác.");
        }
    }
}
