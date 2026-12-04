using LTW09.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LTW09.ViewComponents;

public class FeaturedProductsViewComponent(FlowerShopDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int count = 4)
    {
        var products = await db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.Category!.IsActive && p.IsFeatured)
            .OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt)
            .Take(count)
            .ToListAsync();

        return View(products);
    }
}
