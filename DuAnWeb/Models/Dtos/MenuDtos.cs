namespace DuAnWeb.Models.Dtos;

public class MenuDto
{
    public IReadOnlyList<MenuCategoryDto> Categories { get; set; } = Array.Empty<MenuCategoryDto>();
    public IReadOnlyList<MenuItemDto> Items { get; set; } = Array.Empty<MenuItemDto>();
}

public class MenuCategoryDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}

public class MenuItemDto
{
    public long ItemId { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsAvailable { get; set; }
}

public class TableResponseDto
{
    public int TableId { get; set; }
    public string TableCode { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string QrToken { get; set; } = string.Empty;
}
