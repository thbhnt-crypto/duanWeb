namespace DuAnWeb.Models.ViewModels.Customer;

public class CustomerHomeViewModel
{
    public int TableId { get; set; }

    public string TableName { get; set; } = string.Empty;

    public string QrToken { get; set; } = string.Empty;

    public int SessionId { get; set; }

    public List<string> Categories { get; set; } = new();

    public List<MenuItemCardViewModel> MenuItems { get; set; } = new();

    public string? CustomerName { get; set; }

    public string? CustomerPhone { get; set; }
}
