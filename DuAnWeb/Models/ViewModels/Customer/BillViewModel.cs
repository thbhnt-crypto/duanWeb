namespace DuAnWeb.Models.ViewModels.Customer;

public class BillViewModel
{
    public int TableId { get; set; }

    public int SessionId { get; set; }

    public string TableName { get; set; } = string.Empty;

    public string QrToken { get; set; } = string.Empty;

    public bool PaymentRequested { get; set; }

    public DateTime? RequestedAt { get; set; }

    public List<CustomerOrderViewModel> Orders { get; set; } = new();

    public decimal Total => Orders.Sum(order => order.Total);
}
