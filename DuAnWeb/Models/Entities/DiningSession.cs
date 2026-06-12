namespace DuAnWeb.Models.Entities;

public class DiningSession
{
    public long SessionId { get; set; }
    public int TableId { get; set; }
    public long? CustomerId { get; set; }
    public string SessionCode { get; set; } = string.Empty;
    public DateTime OpenedAt { get; set; } = DateTime.Now;
    public DateTime? ClosedAt { get; set; }
    public string OpenedSource { get; set; } = "QR_CUSTOMER";
    public string? Note { get; set; }
    public string? CustomerNameSnapshot { get; set; }
    public string? CustomerPhoneSnapshot { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
    public RestaurantTable Table { get; set; } = null!;
    public CustomerProfile? Customer { get; set; }
    public Bill? Bill { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<CustomerFeedback> CustomerFeedbacks { get; set; } = new List<CustomerFeedback>();
}
