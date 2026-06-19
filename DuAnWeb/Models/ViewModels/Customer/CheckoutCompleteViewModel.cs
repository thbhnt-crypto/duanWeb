namespace DuAnWeb.Models.ViewModels.Customer;

public class CheckoutCompleteViewModel
{
    public int SessionId { get; set; }

    public string TableName { get; set; } = string.Empty;

    public string BillCode { get; set; } = string.Empty;

    public decimal FinalAmount { get; set; }

    public DateTime? PaidAt { get; set; }

    public Guid? FeedbackToken { get; set; }
}
