namespace DuAnWeb.Models.Entities;

public class CustomerProfile
{
    public long CustomerId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastSeenAt { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<DiningSession> DiningSessions { get; set; } = new List<DiningSession>();
}
