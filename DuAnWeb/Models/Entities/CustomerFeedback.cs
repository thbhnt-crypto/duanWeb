namespace DuAnWeb.Models.Entities;

public class CustomerFeedback
{
    public long FeedbackId { get; set; }
    public long? BillId { get; set; }
    public long? SessionId { get; set; }
    public int? TableId { get; set; }
    public string? TableNameSnapshot { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public byte? Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public Bill? Bill { get; set; }
    public DiningSession? Session { get; set; }
    public RestaurantTable? Table { get; set; }
}
