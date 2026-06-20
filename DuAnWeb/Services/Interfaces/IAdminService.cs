using DuAnWeb.Models.Dtos;

namespace DuAnWeb.Services.Interfaces;

public interface IAdminService
{
    Task<AdminDashboardDto> GetDashboardAsync();
    Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(bool includeInactive = true);
    Task CreateCategoryAsync(CreateCategoryRequest request);
    Task UpdateCategoryAsync(int id, UpdateCategoryRequest request);
    Task DeleteCategoryAsync(int id);
    Task<IReadOnlyList<AdminMenuItemDto>> GetMenuItemsAsync(bool includeInactive = true);
    Task CreateMenuItemAsync(CreateMenuItemRequest request);
    Task UpdateMenuItemAsync(long id, UpdateMenuItemRequest request);
    Task DeleteMenuItemAsync(long id);
    Task SetMenuItemAvailabilityAsync(long id, bool isAvailable, long? changedByUserId);
    Task<IReadOnlyList<AdminTableDto>> GetTablesAsync(string baseUrl);
    Task<AdminTableDto?> GetTableAsync(int id, string baseUrl);
    Task<IReadOnlyList<AdminDailyStockDto>> GetTodayStocksAsync();
    Task UpdateTodayStockAsync(long itemId, UpdateDailyStockRequest request);
    Task<IReadOnlyList<AdminFeedbackDto>> GetFeedbacksAsync();
    Task<IReadOnlyList<AdminPaidBillDto>> GetPaidBillsAsync(DateTime fromDate, DateTime toDate, string? search = null);
    Task<IReadOnlyList<RevenueReportLineDto>> GetRevenueReportAsync(DateTime? fromDate, DateTime? toDate);
}
