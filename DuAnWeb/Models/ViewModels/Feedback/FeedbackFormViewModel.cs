using System.ComponentModel.DataAnnotations;

namespace DuAnWeb.Models.ViewModels.Feedback;

public class FeedbackFormViewModel
{
    [Required]
    public Guid Token { get; set; }

    public long BillId { get; set; }

    public string BillCode { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public string? CustomerName { get; set; }

    public string? CustomerPhone { get; set; }

    [Range(1, 5)]
    public byte Rating { get; set; } = 5;

    [Required]
    [StringLength(1000)]
    public string Comment { get; set; } = string.Empty;
}
