namespace DuAnWeb.Models.Entities;

public class MenuItem
{
    public long ItemId { get; set; }
    public int CategoryId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public int DefaultDailyQuantity { get; set; } = 30;
    public bool IsAvailable { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long? AvailabilityChangedByUserId { get; set; }
    public DateTime? AvailabilityChangedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
    public MenuCategory Category { get; set; } = null!;
    public User? AvailabilityChangedByUser { get; set; }
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<DailyMenuStock> DailyStocks { get; set; } = new List<DailyMenuStock>();
}
