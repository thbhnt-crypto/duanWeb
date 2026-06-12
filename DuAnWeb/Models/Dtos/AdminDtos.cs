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
}
