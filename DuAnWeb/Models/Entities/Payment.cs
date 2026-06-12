namespace DuAnWeb.Models.Entities;

public class Payment
{
    public long PaymentId { get; set; }
    public long BillId { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public long ConfirmedByUserId { get; set; }
    public DateTime ConfirmedAt { get; set; } = DateTime.Now;
    public string? TransactionRef { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public Bill Bill { get; set; } = null!;
    public User ConfirmedByUser { get; set; } = null!;
}
