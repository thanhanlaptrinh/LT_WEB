namespace LTW09.ViewModels;

public class RevenueReportViewModel
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Doanh thu chỉ được tính từ các đơn hàng có trạng thái "Completed".
    /// Tuyệt đối không tính các đơn đã hủy (Cancelled) hoặc đang chờ (Pending/Preparing/Shipping).
    /// </summary>
    public decimal TotalRevenue { get; set; }

    public int CompletedOrdersCount { get; set; }
    public int CancelledOrdersCount { get; set; }
    public int ProcessingOrdersCount { get; set; }
    public int TotalOrdersCount { get; set; }

    public List<OrderStatusStat> StatusBreakdown { get; set; } = new();
    public List<DailyRevenueStat> DailyRevenues { get; set; } = new();
    public List<TopProductStat> TopProducts { get; set; } = new();
}

public class OrderStatusStat
{
    public string Status { get; set; } = "";
    public string DisplayStatus { get; set; } = "";
    public int OrderCount { get; set; }
    public decimal TotalAmount { get; set; }
}

public class DailyRevenueStat
{
    public DateTime Date { get; set; }
    public int CompletedOrders { get; set; }
    public decimal CompletedRevenue { get; set; }
}

public class TopProductStat
{
    public int? ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int TotalQuantitySold { get; set; }
    public decimal TotalSalesAmount { get; set; }
}
