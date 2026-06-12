using DuAnWeb.Models.Enums;

namespace DuAnWeb.Models.Entities;

public class RestaurantTable
{
    public int TableId { get; set; }
    public string TableCode { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public byte? Capacity { get; set; }
    public Guid QrToken { get; set; } = Guid.NewGuid();
    public TableStatus Status { get; set; } = TableStatus.EMPTY;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
    public ICollection<DiningSession> DiningSessions { get; set; } = new List<DiningSession>();
    public ICollection<CustomerFeedback> CustomerFeedbacks { get; set; } = new List<CustomerFeedback>();
}
