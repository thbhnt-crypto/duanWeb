using System.ComponentModel.DataAnnotations;

namespace DuAnWeb.Models.Dtos;

public class AdminCategoryDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int MenuItemCount { get; set; }
}

public class CreateCategoryRequest
{
    [Required(ErrorMessage = "Tên danh mục là bắt buộc.")]
    [StringLength(100)]
    public string CategoryName { get; set; } = string.Empty;

    [Range(0, 999)]
    public int DisplayOrder { get; set; }
}

public class UpdateCategoryRequest : CreateCategoryRequest
{
    public bool IsActive { get; set; }
}

public class AdminMenuItemDto
{
    public long ItemId { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public int DefaultDailyQuantity { get; set; } = 30;
    public bool IsAvailable { get; set; }
    public bool IsActive { get; set; }
}

public class CreateMenuItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Tên món là bắt buộc.")]
    [StringLength(150)]
    public string ItemName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(0, 100000000, ErrorMessage = "Giá bán không hợp lệ.")]
    public decimal Price { get; set; }

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    [Range(0, 100000, ErrorMessage = "Số suất mặc định không hợp lệ.")]
    public int DefaultDailyQuantity { get; set; } = 30;

    public bool IsAvailable { get; set; } = true;
}

public class UpdateMenuItemRequest : CreateMenuItemRequest
{
    public bool IsActive { get; set; } = true;
}

public class AdminTableDto
{
    public int TableId { get; set; }
    public string TableCode { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public byte? Capacity { get; set; }
    public string QrToken { get; set; } = string.Empty;
    public string QrUrl { get; set; } = string.Empty;
    public string QrImagePath { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class AdminDashboardDto
{
    public int CategoryCount { get; set; }
    public int MenuItemCount { get; set; }
    public int AvailableItemCount { get; set; }
    public int TableCount { get; set; }
    public int ServingTableCount { get; set; }
    public int UserCount { get; set; }
    public decimal TodayRevenue { get; set; }
    public int PaidBillCount { get; set; }
    public int NewFeedbackCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int LowStockCount { get; set; }
    public IReadOnlyList<AdminBestSellerDto> BestSellers { get; set; } = Array.Empty<AdminBestSellerDto>();
    public IReadOnlyList<AdminStockWarningDto> StockWarnings { get; set; } = Array.Empty<AdminStockWarningDto>();
    public IReadOnlyList<AdminHourlyRevenueDto> HourlyRevenue { get; set; } = Array.Empty<AdminHourlyRevenueDto>();
    public IReadOnlyList<AdminCategoryDistributionDto> CategoryDistribution { get; set; } = Array.Empty<AdminCategoryDistributionDto>();
}

public class AdminHourlyRevenueDto
{
    public int Hour { get; set; }
    public string HourLabel { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
}

public class AdminCategoryDistributionDto
{
    public string CategoryName { get; set; } = string.Empty;
    public int ItemCount { get; set; }
}

public class AdminBestSellerDto
{
    public string ItemName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int QuantitySold { get; set; }
    public decimal Revenue { get; set; }
}

public class AdminStockWarningDto
{
    public string ItemName { get; set; } = string.Empty;
    public int RemainingQuantity { get; set; }
}

public class AdminDailyStockDto
{
    public long StockId { get; set; }
    public long ItemId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public int DefaultDailyQuantity { get; set; }
    public int OpeningQuantity { get; set; }
    public int RemainingQuantity { get; set; }
    public int SoldQuantity => Math.Max(0, OpeningQuantity - RemainingQuantity);
    public bool IsOutOfStock => RemainingQuantity <= 0;
}

public class UpdateDailyStockRequest
{
    [Range(0, 100000)]
    public int DefaultDailyQuantity { get; set; }

    [Range(0, 100000)]
    public int OpeningQuantity { get; set; }

    [Range(0, 100000)]
    public int RemainingQuantity { get; set; }
}

public class AdminFeedbackDto
{
    public long FeedbackId { get; set; }
    public string BillCode { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public byte? Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AdminPaidBillDto
{
    public long BillId { get; set; }

    public int SessionId { get; set; }

    public string BillCode { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerPhone { get; set; } = string.Empty;

    public DateTime PaidAt { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string PaymentMethodLabel => PaymentMethod.ToUpperInvariant() switch
    {
        "CASH" => "Tiền mặt",
        "BANK_TRANSFER" => "Chuyển khoản",
        "CARD" => "Thẻ ngân hàng",
        "E_WALLET" => "Ví điện tử",
        _ => string.IsNullOrWhiteSpace(PaymentMethod) ? "Không xác định" : PaymentMethod
    };

    public decimal FinalAmount { get; set; }

    public string CashierName { get; set; } = string.Empty;

    public byte? FeedbackRating { get; set; }
}

public class RevenueReportLineDto
{
    public string BillCode { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public DateTime? PaidAt { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal ServiceFeeAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal FinalAmount { get; set; }
}
