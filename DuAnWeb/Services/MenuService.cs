using DuAnWeb.Data;
using DuAnWeb.Models.Dtos;
using DuAnWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Services;

public class MenuService(ApplicationDbContext db) : IMenuService
{
    public async Task<MenuDto> GetFullMenuAsync()
        => new() { Categories = await GetCategoriesAsync(), Items = await GetItemsAsync() };

    public async Task<IReadOnlyList<MenuCategoryDto>> GetCategoriesAsync()
        => await db.MenuCategories.AsNoTracking()
            .Where(x => !x.IsDeleted && x.IsActive)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.CategoryName)
            .Select(x => new MenuCategoryDto
            {
                CategoryId = x.CategoryId,
                CategoryName = x.CategoryName,
                DisplayOrder = x.DisplayOrder
            })
            .ToListAsync();

    public async Task<IReadOnlyList<MenuItemDto>> GetItemsAsync(int? categoryId = null)
    {
        var query = db.MenuItems.AsNoTracking().Where(x => !x.IsDeleted && !x.Category.IsDeleted && x.IsActive && x.Category.IsActive);
        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        return await ToDto(query).ToListAsync();
    }

    public async Task<IReadOnlyList<MenuItemDto>> SearchItemsAsync(string keyword)
    {
        var normalized = keyword.Trim();
        var query = db.MenuItems.AsNoTracking()
            .Where(x => !x.IsDeleted && !x.Category.IsDeleted && x.IsActive && x.Category.IsActive && x.ItemName.Contains(normalized));
        return await ToDto(query).ToListAsync();
    }

    private static IQueryable<MenuItemDto> ToDto(IQueryable<Models.Entities.MenuItem> query)
        => query.OrderBy(x => x.Category.DisplayOrder).ThenBy(x => x.ItemName).Select(x => new MenuItemDto
        {
            ItemId = x.ItemId,
            CategoryId = x.CategoryId,
            CategoryName = x.Category.CategoryName,
            ItemName = x.ItemName,
            Description = x.Description,
            Price = x.Price,
            ImageUrl = x.ImageUrl,
            IsAvailable = x.IsAvailable
        });
}
