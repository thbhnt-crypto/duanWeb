namespace DuAnWeb.Models.ViewModels.Customer;

public class PlaceOrderViewModel
{
    public string QrToken { get; set; } = string.Empty;

    public int SessionId { get; set; }

    public string? CustomerName { get; set; }

    public string? PhoneNumber { get; set; }

    public List<CartItemViewModel> Items { get; set; } = new();
}
