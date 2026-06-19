namespace DuAnWeb.Models.ViewModels.Cashier;

public class CashierTablesPageViewModel
{
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public List<CashierTableViewModel> Tables { get; set; } = new();

    public int TableCount => Tables.Count;

    public int ServingCount => Tables.Count(x => x.SessionId.HasValue);

    public int PaymentRequestedCount => Tables.Count(x => string.Equals(x.PaymentStatus, "PAYMENT_REQUESTED", StringComparison.OrdinalIgnoreCase));
}
