namespace DuAnWeb.Models.ViewModels.Customer;

public class OrderHistoryViewModel
{
    public int SessionId { get; set; }

    public string TableName { get; set; } = string.Empty;

    public string QrToken { get; set; } = string.Empty;

    public List<CustomerOrderViewModel> Orders { get; set; } = new();
}
