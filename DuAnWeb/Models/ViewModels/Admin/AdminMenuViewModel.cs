using DuAnWeb.Models.Dtos;

namespace DuAnWeb.Models.ViewModels.Admin;

public class AdminMenuViewModel
{
    public IReadOnlyList<AdminCategoryDto> Categories { get; set; } = Array.Empty<AdminCategoryDto>();
    public IReadOnlyList<AdminMenuItemDto> MenuItems { get; set; } = Array.Empty<AdminMenuItemDto>();
}
