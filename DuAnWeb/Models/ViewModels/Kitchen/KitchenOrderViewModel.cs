namespace DuAnWeb.Models.ViewModels.Kitchen;

public class KitchenOrderViewModel
{
    public long OrderId { get; set; }

    public int OrderNo { get; set; }

    public long SessionId { get; set; }

    public string SessionCode { get; set; } = string.Empty;

    public string TableCode { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public DateTime OrderedAt { get; set; }

    public int WaitingMinutes { get; set; }

    public List<KitchenOrderItemViewModel> Items { get; set; } = new();

    public int PreparingCount => Items.Count(x => string.Equals(x.PrepStatus, "PREPARING", StringComparison.OrdinalIgnoreCase));

    public int DoneCount => Items.Count(x => string.Equals(x.PrepStatus, "DONE", StringComparison.OrdinalIgnoreCase));
}
