namespace DuAnWeb.Models.ViewModels.Cashier;

public class BillLineViewModel
{
    public long OrderId { get; set; }

    public int OrderNo { get; set; }

    public long OrderItemId { get; set; }

    public string ItemName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;

    public string PrepStatus { get; set; } = string.Empty;
}
