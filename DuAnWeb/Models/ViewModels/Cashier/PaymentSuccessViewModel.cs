namespace DuAnWeb.Models.ViewModels.Cashier;

public class PaymentSuccessViewModel
{
    public long BillId { get; set; }

    public string BillCode { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public decimal FinalAmount { get; set; }

    public DateTime PaidAt { get; set; }

    public Guid? FeedbackToken { get; set; }
}
