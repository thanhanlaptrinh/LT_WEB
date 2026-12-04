using LTW09.Data;
using LTW09.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LTW09.Controllers;

[Authorize(Roles = "Admin,Manager")]
public class AdminReportsController(FlowerShopDbContext db, ILogger<AdminReportsController> logger) : Controller
{
    private static readonly Dictionary<string, string> StatusNames = new()
    {
        { "Pending", "Chờ xác nhận" },
        { "Confirmed", "Đã xác nhận" },
        { "Preparing", "Đang cắm hoa" },
        { "Shipping", "Đang giao" },
        { "Completed", "Hoàn tất thành công" },
        { "Cancelled", "Đã hủy" }
    };

    // GET: /AdminReports
    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate)
    {
        // Mặc định 30 ngày gần nhất nếu chưa lọc
        var today = DateTime.Today;
        var start = fromDate?.Date ?? today.AddDays(-29);
        var end = toDate?.Date ?? today;

        if (start > end)
        {
            ModelState.AddModelError("", "Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            var fallbackModel = new RevenueReportViewModel
            {
                FromDate = start,
                ToDate = end
            };
            return View(fallbackModel);
        }

        // Tính đến hết 23:59:59 của ngày kết thúc
        var endDateTime = end.AddDays(1).AddTicks(-1);

        logger.LogInformation("Người dùng {User} tra cứu báo cáo doanh thu từ {Start:yyyy-MM-dd} đến {End:yyyy-MM-dd}",
            User?.Identity?.Name ?? "N/A", start, end);

        // 1. Phân nhóm theo trạng thái đơn hàng trong khoảng ngày chọn
        var statusGroups = await db.Orders.AsNoTracking()
            .Where(o => o.CreatedAt >= start && o.CreatedAt <= endDateTime)
            .GroupBy(o => o.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count(),
                Total = g.Sum(o => o.TotalAmount)
            })
            .ToListAsync();

        var breakdown = statusGroups.Select(g => new OrderStatusStat
        {
            Status = g.Status,
            DisplayStatus = StatusNames.TryGetValue(g.Status, out var name) ? name : g.Status,
            OrderCount = g.Count,
            TotalAmount = g.Total
        }).OrderByDescending(x => x.TotalAmount).ToList();

        // 2. Doanh thu thực tế CHỈ tính đơn "Completed", loại trừ đơn Cancelled và đơn đang xử lý
        var completedStat = breakdown.FirstOrDefault(x => x.Status == "Completed");
        var completedRevenue = completedStat?.TotalAmount ?? 0m;
        var completedCount = completedStat?.OrderCount ?? 0;
        var cancelledCount = breakdown.FirstOrDefault(x => x.Status == "Cancelled")?.OrderCount ?? 0;
        var processingCount = breakdown
            .Where(x => x.Status is "Pending" or "Confirmed" or "Preparing" or "Shipping")
            .Sum(x => x.OrderCount);
        var totalOrders = breakdown.Sum(x => x.OrderCount);

        // 3. Diễn biến doanh thu theo từng ngày của các đơn Completed
        var completedOrdersList = await db.Orders.AsNoTracking()
            .Where(o => o.Status == "Completed" && o.CreatedAt >= start && o.CreatedAt <= endDateTime)
            .Select(o => new { o.CreatedAt, o.TotalAmount })
            .ToListAsync();

        var dailyRevenues = completedOrdersList
            .GroupBy(o => o.CreatedAt.Date)
            .Select(g => new DailyRevenueStat
            {
                Date = g.Key,
                CompletedOrders = g.Count(),
                CompletedRevenue = g.Sum(x => x.TotalAmount)
            })
            .OrderBy(x => x.Date)
            .ToList();

        // 4. Top 5 sản phẩm bán chạy nhất từ các đơn hàng thành công (Completed)
        var topProducts = await db.OrderItems.AsNoTracking()
            .Where(i => i.Order != null && i.Order.Status == "Completed"
                        && i.Order.CreatedAt >= start && i.Order.CreatedAt <= endDateTime)
            .GroupBy(i => new { i.ProductId, i.ProductName })
            .Select(g => new TopProductStat
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                TotalQuantitySold = g.Sum(i => i.Quantity),
                TotalSalesAmount = g.Sum(i => i.LineTotal)
            })
            .OrderByDescending(x => x.TotalQuantitySold)
            .Take(5)
            .ToListAsync();

        var viewModel = new RevenueReportViewModel
        {
            FromDate = start,
            ToDate = end,
            TotalRevenue = completedRevenue,
            CompletedOrdersCount = completedCount,
            CancelledOrdersCount = cancelledCount,
            ProcessingOrdersCount = processingCount,
            TotalOrdersCount = totalOrders,
            StatusBreakdown = breakdown,
            DailyRevenues = dailyRevenues,
            TopProducts = topProducts
        };

        return View(viewModel);
    }
}
