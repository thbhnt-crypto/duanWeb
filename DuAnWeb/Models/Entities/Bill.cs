using DuAnWeb.Models.Enums;

namespace DuAnWeb.Models.Entities;

public class Bill
{
    public long BillId { get; set; }
    public long SessionId { get; set; }
    public string BillCode { get; set; } = string.Empty;
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.UNPAID;
    public DateTime? RequestedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public Guid? FeedbackToken { get; set; }
    public DateTime? FeedbackExpiresAt { get; set; }
    public long? CashierUserId { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
    public DiningSession Session { get; set; } = null!;
    public User? CashierUser { get; set; }
    public Payment? Payment { get; set; }
    public ICollection<CustomerFeedback> CustomerFeedbacks { get; set; } = new List<CustomerFeedback>();
}
