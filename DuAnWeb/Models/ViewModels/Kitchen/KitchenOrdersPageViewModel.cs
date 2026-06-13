namespace DuAnWeb.Models.ViewModels.Kitchen;

public class KitchenOrdersPageViewModel
{
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public List<KitchenOrderViewModel> Orders { get; set; } = new();

    public int ActiveOrderCount => Orders.Count;

    public int PreparingItemCount => Orders.Sum(x => x.PreparingCount);

    public int DoneItemCount => Orders.Sum(x => x.DoneCount);
}
