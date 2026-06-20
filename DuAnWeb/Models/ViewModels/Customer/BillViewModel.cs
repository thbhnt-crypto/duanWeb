namespace DuAnWeb.Models.ViewModels.Customer;

public class BillViewModel
{
    public long? BillId { get; set; }

    public int TableId { get; set; }

    public int SessionId { get; set; }

    public string TableName { get; set; } = string.Empty;

    public string SessionCode { get; set; } = string.Empty;

    public DateTime OpenedAt { get; set; }

    public string QrToken { get; set; } = string.Empty;

    public string BillCode { get; set; } = string.Empty;

    public decimal? FinalAmount { get; set; }

    public decimal SubtotalAmount { get; set; }

    public decimal ServiceFeeAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal DiscountAmount { get; set; }

    public bool PaymentRequested { get; set; }

    public bool IsPaid { get; set; }

    public DateTime? RequestedAt { get; set; }

    public DateTime? PaidAt { get; set; }

    public string? PaymentMethod { get; set; }

    public decimal? PaymentAmount { get; set; }

    public string? TransactionRef { get; set; }

    public string? CashierName { get; set; }

    public Guid? FeedbackToken { get; set; }

    public DateTime? FeedbackExpiresAt { get; set; }

    public bool CanSubmitFeedback { get; set; }

    public byte? FeedbackRating { get; set; }

    public string? FeedbackComment { get; set; }

    public DateTime? FeedbackSubmittedAt { get; set; }

    public List<CustomerOrderViewModel> Orders { get; set; } = new();

    public decimal Total => Orders.Sum(order => order.Total);

    public string? CustomerName { get; set; }

    public string? CustomerPhone { get; set; }
}
