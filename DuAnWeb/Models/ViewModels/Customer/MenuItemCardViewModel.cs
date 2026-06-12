namespace DuAnWeb.Models.ViewModels.Customer;

public class MenuItemCardViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public bool IsAvailable { get; set; } = true;

    public bool IsBestSeller { get; set; }
}
