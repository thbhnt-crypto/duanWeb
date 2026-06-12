namespace DuAnWeb.Models.Entities;

public class Order
{
    public long OrderId { get; set; }
    public long SessionId { get; set; }
    public int OrderNo { get; set; }
    public DateTime OrderedAt { get; set; } = DateTime.Now;
    public string OrderSource { get; set; } = "CUSTOMER_WEB";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DiningSession Session { get; set; } = null!;
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
