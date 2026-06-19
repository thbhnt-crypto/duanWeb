namespace DuAnWeb.Models.ViewModels.Customer;

public class BillViewModel
{
    public int TableId { get; set; }

    public int SessionId { get; set; }

    public string TableName { get; set; } = string.Empty;

    public string QrToken { get; set; } = string.Empty;

    public string BillCode { get; set; } = string.Empty;

    public decimal? FinalAmount { get; set; }

    public bool PaymentRequested { get; set; }

    public bool IsPaid { get; set; }

    public DateTime? RequestedAt { get; set; }

    public DateTime? PaidAt { get; set; }

    public Guid? FeedbackToken { get; set; }

    public List<CustomerOrderViewModel> Orders { get; set; } = new();

    public decimal Total => Orders.Sum(order => order.Total);

    public string? CustomerName { get; set; }

    public string? CustomerPhone { get; set; }
}
