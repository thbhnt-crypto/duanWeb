namespace DuAnWeb.Models.Entities;

public class DailyMenuStock
{
    public long StockId { get; set; }

    public long MenuItemId { get; set; }

    public DateTime StockDate { get; set; }

    public int OpeningQuantity { get; set; } = 30;

    public int RemainingQuantity { get; set; } = 30;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? UpdatedAt { get; set; }

    public MenuItem MenuItem { get; set; } = null!;
}
