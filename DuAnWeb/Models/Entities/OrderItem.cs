using DuAnWeb.Models.Enums;

namespace DuAnWeb.Models.Entities;

public class OrderItem
{
    public long OrderItemId { get; set; }
    public long OrderId { get; set; }
    public long MenuItemId { get; set; }
    public string ItemNameSnapshot { get; set; } = string.Empty;
    public decimal UnitPriceSnapshot { get; set; }
    public int Quantity { get; set; }
    public string? LineNote { get; set; }
    public PrepStatus PrepStatus { get; set; } = PrepStatus.PREPARING;
    public DateTime? PreparedAt { get; set; }
    public long? PreparedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
    public Order Order { get; set; } = null!;
    public MenuItem MenuItem { get; set; } = null!;
    public User? PreparedByUser { get; set; }
}
