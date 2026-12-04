using LTW09.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LTW09.ViewComponents;

public class CategoryNavViewComponent(FlowerShopDbContext db) : ViewComponent
{
    public class CategoryNavItem
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = "";
        public string Slug { get; set; } = "";
        public int ProductCount { get; set; }
        public bool IsSelected { get; set; }
    }

    public async Task<IViewComponentResult> InvokeAsync(string? selectedCategory = null)
    {
        var items = await db.Categories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryNavItem
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Slug = c.Slug,
                ProductCount = db.Products.Count(p => p.CategoryId == c.CategoryId && p.IsActive),
                IsSelected = c.Slug == selectedCategory
            })
            .ToListAsync();

        return View(items);
    }
}
