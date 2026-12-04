using System.ComponentModel.DataAnnotations;

namespace LTW09.Models;

public class Product
{
    public int ProductId { get; set; }
    [Required] public int CategoryId { get; set; }
    [Required, StringLength(160)] public string Name { get; set; } = "";
    [Required, StringLength(180)] public string Slug { get; set; } = "";
    [StringLength(1000)] public string? Description { get; set; }
    [StringLength(80)] public string? Label { get; set; }
    [Range(0, 9999999999999999)] public decimal Price { get; set; }
    [Range(0, int.MaxValue)] public int StockQuantity { get; set; }
    [Required, StringLength(500)] public string ImageUrl { get; set; } = "/assets/tulips.jpg";
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }

    // Nghiệp vụ khuyến mãi: Mức giảm (%) và thời gian áp dụng
    [Range(0, 90)] public int DiscountPercent { get; set; } = 0;
    public DateTime? DiscountStartUtc { get; set; }
    public DateTime? DiscountEndUtc { get; set; }

    /// <summary>
    /// Kiểm tra khuyến mãi có đang còn hiệu lực tại thời điểm hiện tại hay không.
    /// Tự động hết hạn theo thời gian mà không cần cron job hay background task.
    /// </summary>
    public bool IsDiscountActive => DiscountPercent > 0
        && (!DiscountStartUtc.HasValue || DateTime.UtcNow >= DiscountStartUtc.Value)
        && (!DiscountEndUtc.HasValue || DateTime.UtcNow <= DiscountEndUtc.Value);

    /// <summary>
    /// Giá thực tế áp dụng sau khi trừ khuyến mãi (nếu có). Làm tròn đến hàng đơn vị đồng.
    /// </summary>
    public decimal EffectivePrice => IsDiscountActive
        ? decimal.Round(Price * (100 - DiscountPercent) / 100m, 0, MidpointRounding.AwayFromZero)
        : Price;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Category? Category { get; set; }
}
