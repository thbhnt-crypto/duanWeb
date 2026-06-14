using DuAnWeb.Data;
using DuAnWeb.Models.Dtos;
using DuAnWeb.Models.Entities;
using DuAnWeb.Models.Enums;
using DuAnWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Services;

public class AdminService(ApplicationDbContext db, IQrService qrService) : IAdminService
{
    public async Task<AdminDashboardDto> GetDashboardAsync()
        => new()
        {
            CategoryCount = await db.MenuCategories.CountAsync(x => !x.IsDeleted && x.IsActive),
            MenuItemCount = await db.MenuItems.CountAsync(x => !x.IsDeleted && x.IsActive),
            AvailableItemCount = await db.MenuItems.CountAsync(x => !x.IsDeleted && x.IsActive && x.IsAvailable),
            TableCount = await db.RestaurantTables.CountAsync(x => x.IsActive),
            ServingTableCount = await db.RestaurantTables.CountAsync(x => x.Status != TableStatus.EMPTY),
            UserCount = await db.Users.CountAsync(x => x.IsActive)
        };

    public async Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(bool includeInactive = true)
        => await db.MenuCategories.AsNoTracking()
            .Where(x => !x.IsDeleted && (includeInactive || x.IsActive))
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.CategoryName)
            .Select(x => new AdminCategoryDto
            {
                CategoryId = x.CategoryId,
                CategoryName = x.CategoryName,
                DisplayOrder = x.DisplayOrder,
                IsActive = x.IsActive,
                MenuItemCount = x.MenuItems.Count(item => !item.IsDeleted && (includeInactive || item.IsActive))
            })
            .ToListAsync();

    public async Task CreateCategoryAsync(CreateCategoryRequest request)
    {
        var name = NormalizeRequired(request.CategoryName, "Tên danh mục là bắt buộc.");
        await EnsureCategoryNameUniqueAsync(name);

        db.MenuCategories.Add(new MenuCategory
        {
            CategoryName = name,
            DisplayOrder = request.DisplayOrder,
            IsActive = true
        });
        await db.SaveChangesAsync();
    }

    public async Task UpdateCategoryAsync(int id, UpdateCategoryRequest request)
    {
        var category = await db.MenuCategories.SingleOrDefaultAsync(x => x.CategoryId == id && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Không tìm thấy danh mục.");
        var name = NormalizeRequired(request.CategoryName, "Tên danh mục là bắt buộc.");
        await EnsureCategoryNameUniqueAsync(name, id);

        category.CategoryName = name;
        category.DisplayOrder = request.DisplayOrder;
        category.IsActive = request.IsActive;
        category.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
    }

    public async Task DeleteCategoryAsync(int id)
    {
        var category = await db.MenuCategories.SingleOrDefaultAsync(x => x.CategoryId == id && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Không tìm thấy danh mục.");

        if (await db.MenuItems.AnyAsync(x => x.CategoryId == id && !x.IsDeleted))
        {
            throw new InvalidOperationException("Danh mục còn món ăn. Hãy xóa hoặc chuyển các món trước.");
        }

        category.IsDeleted = true;
        category.IsActive = false;
        category.DeletedAt = DateTime.Now;
        category.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AdminMenuItemDto>> GetMenuItemsAsync(bool includeInactive = true)
        => await db.MenuItems.AsNoTracking()
            .Where(x => !x.IsDeleted && !x.Category.IsDeleted && (includeInactive || (x.IsActive && x.Category.IsActive)))
            .OrderBy(x => x.Category.DisplayOrder)
            .ThenBy(x => x.ItemName)
            .Select(x => new AdminMenuItemDto
            {
                ItemId = x.ItemId,
                CategoryId = x.CategoryId,
                CategoryName = x.Category.CategoryName,
                ItemName = x.ItemName,
                Description = x.Description,
                Price = x.Price,
                ImageUrl = x.ImageUrl,
                IsAvailable = x.IsAvailable,
                IsActive = x.IsActive
            })
            .ToListAsync();

    public async Task CreateMenuItemAsync(CreateMenuItemRequest request)
    {
        await ValidateMenuRequestAsync(request.CategoryId, request.ItemName, request.Price);
        db.MenuItems.Add(new MenuItem
        {
            CategoryId = request.CategoryId,
            ItemName = request.ItemName.Trim(),
            Description = NormalizeOptional(request.Description),
            Price = request.Price,
            ImageUrl = NormalizeOptional(request.ImageUrl),
            IsAvailable = request.IsAvailable,
            IsActive = true
        });
        await db.SaveChangesAsync();
    }

    public async Task UpdateMenuItemAsync(long id, UpdateMenuItemRequest request)
    {
        var item = await db.MenuItems.SingleOrDefaultAsync(x => x.ItemId == id && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Không tìm thấy món ăn.");
        await ValidateMenuRequestAsync(request.CategoryId, request.ItemName, request.Price);

        item.CategoryId = request.CategoryId;
        item.ItemName = request.ItemName.Trim();
        item.Description = NormalizeOptional(request.Description);
        item.Price = request.Price;
        item.ImageUrl = NormalizeOptional(request.ImageUrl);
        item.IsAvailable = request.IsAvailable;
        item.IsActive = request.IsActive;
        item.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
    }

    public async Task DeleteMenuItemAsync(long id)
    {
        var item = await db.MenuItems.SingleOrDefaultAsync(x => x.ItemId == id && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Không tìm thấy món ăn.");

        if (await db.OrderItems.AnyAsync(x => x.MenuItemId == id))
        {
            item.IsDeleted = true;
            item.IsActive = false;
            item.IsAvailable = false;
            item.DeletedAt = DateTime.Now;
            item.UpdatedAt = DateTime.Now;
        }
        else
        {
            db.MenuItems.Remove(item);
        }

        await db.SaveChangesAsync();
    }

    public async Task SetMenuItemAvailabilityAsync(long id, bool isAvailable, long? changedByUserId)
    {
        var item = await db.MenuItems.SingleOrDefaultAsync(x => x.ItemId == id && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Không tìm thấy món ăn.");
        item.IsAvailable = isAvailable;
        item.AvailabilityChangedByUserId = changedByUserId;
        item.AvailabilityChangedAt = DateTime.Now;
        item.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AdminTableDto>> GetTablesAsync(string baseUrl)
    {
        var tables = await db.RestaurantTables.AsNoTracking().OrderBy(x => x.TableCode).ToListAsync();
        return tables.Select(table => new AdminTableDto
        {
            TableId = table.TableId,
            TableCode = table.TableCode,
            TableName = table.TableName,
            Capacity = table.Capacity,
            QrToken = table.QrToken.ToString(),
            QrUrl = qrService.GenerateQrUrl(baseUrl, table.QrToken.ToString()),
            QrImagePath = $"/Admin/TableQr/{table.TableId}",
            Status = table.Status.ToString(),
            IsActive = table.IsActive
        }).ToList();
    }

    public async Task<AdminTableDto?> GetTableAsync(int id, string baseUrl)
    {
        var table = await db.RestaurantTables.AsNoTracking().SingleOrDefaultAsync(x => x.TableId == id);
        if (table == null)
        {
            return null;
        }

        return new AdminTableDto
        {
            TableId = table.TableId,
            TableCode = table.TableCode,
            TableName = table.TableName,
            Capacity = table.Capacity,
            QrToken = table.QrToken.ToString(),
            QrUrl = qrService.GenerateQrUrl(baseUrl, table.QrToken.ToString()),
            QrImagePath = $"/Admin/TableQr/{table.TableId}",
            Status = table.Status.ToString(),
            IsActive = table.IsActive
        };
    }

    private async Task EnsureCategoryNameUniqueAsync(string name, int? excludeId = null)
    {
        var normalized = name.ToLower();
        if (await db.MenuCategories.AnyAsync(x => !x.IsDeleted && x.CategoryName.ToLower() == normalized && (!excludeId.HasValue || x.CategoryId != excludeId.Value)))
        {
            throw new InvalidOperationException("Tên danh mục đã tồn tại.");
        }
    }

    private async Task ValidateMenuRequestAsync(int categoryId, string itemName, decimal price)
    {
        _ = NormalizeRequired(itemName, "Tên món là bắt buộc.");
        if (price < 0)
        {
            throw new ArgumentException("Giá bán không hợp lệ.");
        }

        if (!await db.MenuCategories.AnyAsync(x => x.CategoryId == categoryId && !x.IsDeleted && x.IsActive))
        {
            throw new KeyNotFoundException("Danh mục không tồn tại hoặc đang ngừng hoạt động.");
        }
    }

    private static string NormalizeRequired(string value, string message)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? throw new ArgumentException(message) : normalized;
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
