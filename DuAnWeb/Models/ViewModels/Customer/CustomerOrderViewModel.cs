namespace DuAnWeb.Models.ViewModels.Customer;

public class CustomerOrderViewModel
{
    public int OrderId { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<OrderLineViewModel> Items { get; set; } = new();

    public decimal Total => Items.Sum(item => item.LineTotal);
}
