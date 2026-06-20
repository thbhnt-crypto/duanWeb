namespace DuAnWeb.Models.ViewModels.Customer;

public class OrderHistoryViewModel
{
    public int SessionId { get; set; }

    public string TableName { get; set; } = string.Empty;

    public string QrToken { get; set; } = string.Empty;

    public bool IsPaid { get; set; }

    public string? BillCode { get; set; }

    public DateTime? PaidAt { get; set; }

    public decimal? FinalAmount { get; set; }

    public List<CustomerOrderViewModel> Orders { get; set; } = new();

    public List<CustomerPaidBillSummaryViewModel> PaidBills { get; set; } = new();
}

public class CustomerPaidBillSummaryViewModel
{
    public int SessionId { get; set; }

    public string BillCode { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public DateTime PaidAt { get; set; }

    public decimal FinalAmount { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string PaymentMethodLabel => PaymentMethod.ToUpperInvariant() switch
    {
        "CASH" => "Tiền mặt",
        "BANK_TRANSFER" => "Chuyển khoản",
        "CARD" => "Thẻ ngân hàng",
        "E_WALLET" => "Ví điện tử",
        _ => string.IsNullOrWhiteSpace(PaymentMethod) ? "Đã thanh toán" : PaymentMethod
    };
}
