namespace DuAnWeb.Models.ViewModels.Cashier;

public class BillDetailViewModel
{
    public long SessionId { get; set; }

    public string SessionCode { get; set; } = string.Empty;

    public int TableId { get; set; }

    public string TableName { get; set; } = string.Empty;

    public long? BillId { get; set; }

    public string BillCode { get; set; } = string.Empty;

    public string PaymentStatus { get; set; } = "UNPAID";

    public DateTime? RequestedAt { get; set; }

    public DateTime? PaidAt { get; set; }

    public decimal SubtotalAmount { get; set; }

    public decimal ServiceFeeAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal FinalAmount { get; set; }

    public bool CanPay { get; set; }

    public string? BlockReason { get; set; }

    public Guid? FeedbackToken { get; set; }

    public List<BillLineViewModel> Lines { get; set; } = new();
}
