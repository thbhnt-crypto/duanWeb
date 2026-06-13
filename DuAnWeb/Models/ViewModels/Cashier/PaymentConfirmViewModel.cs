using System.ComponentModel.DataAnnotations;

namespace DuAnWeb.Models.ViewModels.Cashier;

public class PaymentConfirmViewModel
{
    [Required]
    public long SessionId { get; set; }

    [Required]
    public string PaymentMethod { get; set; } = "CASH";

    public string? TransactionRef { get; set; }

    public string? Note { get; set; }
}
