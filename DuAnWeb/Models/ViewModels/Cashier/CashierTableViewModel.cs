namespace DuAnWeb.Models.ViewModels.Cashier;

public class CashierTableViewModel
{
    public int TableId { get; set; }

    public string TableCode { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public long? SessionId { get; set; }

    public string? SessionCode { get; set; }

    public DateTime? OpenedAt { get; set; }

    public DateTime? RequestedAt { get; set; }

    public string PaymentStatus { get; set; } = "UNPAID";

    public int OrderCount { get; set; }

    public int PreparingItemCount { get; set; }

    public int DoneItemCount { get; set; }

    public decimal TotalAmount { get; set; }
}
