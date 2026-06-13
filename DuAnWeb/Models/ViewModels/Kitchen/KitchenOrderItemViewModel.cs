namespace DuAnWeb.Models.ViewModels.Kitchen;

public class KitchenOrderItemViewModel
{
    public long OrderItemId { get; set; }

    public string ItemName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public string? Note { get; set; }

    public string PrepStatus { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
