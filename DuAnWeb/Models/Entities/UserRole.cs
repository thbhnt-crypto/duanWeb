namespace DuAnWeb.Models.Entities;

public class UserRole
{
    public long UserId { get; set; }
    public byte RoleId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public User User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}
