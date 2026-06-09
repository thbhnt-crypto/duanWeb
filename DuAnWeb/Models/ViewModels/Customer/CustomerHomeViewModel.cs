namespace DuAnWeb.Models.ViewModels.Customer;

public class CustomerHomeViewModel
{
    public int TableId { get; set; }

    public string TableName { get; set; } = string.Empty;

    public string QrToken { get; set; } = string.Empty;

    public List<MenuItemCardViewModel> MenuItems { get; set; } = new();
}
