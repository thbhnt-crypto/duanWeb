using DuAnWeb.Models.Dtos;

namespace DuAnWeb.Services.Interfaces;

public interface IMenuService
{
    Task<MenuDto> GetFullMenuAsync();
    Task<IReadOnlyList<MenuCategoryDto>> GetCategoriesAsync();
    Task<IReadOnlyList<MenuItemDto>> GetItemsAsync(int? categoryId = null);
    Task<IReadOnlyList<MenuItemDto>> SearchItemsAsync(string keyword);
}
