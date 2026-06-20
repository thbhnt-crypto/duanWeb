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
    {
        await EnsureTodayStocksAsync();
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var paidBillsToday = await db.Bills
            .AsNoTracking()
            .Where(x => x.PaymentStatus == PaymentStatus.PAID && x.PaidAt >= today && x.PaidAt < tomorrow)
            .ToListAsync();

        var bestSellers = await db.OrderItems
            .AsNoTracking()
            .Where(item => item.Order.Session.Bill != null
                && item.Order.Session.Bill.PaymentStatus == PaymentStatus.PAID
                && item.Order.Session.Bill.PaidAt >= today
                && item.Order.Session.Bill.PaidAt < tomorrow
                && item.PrepStatus != PrepStatus.CANCELLED)
            .GroupBy(item => new { item.MenuItemId, item.ItemNameSnapshot, item.MenuItem.ImageUrl })
            .Select(group => new AdminBestSellerDto
            {
                ItemName = group.Key.ItemNameSnapshot,
                ImageUrl = group.Key.ImageUrl,
                QuantitySold = group.Sum(item => item.Quantity),
                Revenue = group.Sum(item => item.UnitPriceSnapshot * item.Quantity)
            })
            .OrderByDescending(item => item.QuantitySold)
            .ThenByDescending(item => item.Revenue)
            .Take(5)
            .ToListAsync();

        var revenueByHour = paidBillsToday
            .Where(bill => bill.PaidAt.HasValue)
            .GroupBy(bill => bill.PaidAt!.Value.Hour)
            .ToDictionary(group => group.Key, group => group.Sum(bill => bill.FinalAmount));

        var firstHour = revenueByHour.Count == 0 ? 8 : Math.Min(8, revenueByHour.Keys.Min());
        var lastHour = revenueByHour.Count == 0 ? 22 : Math.Max(22, revenueByHour.Keys.Max());
        var hourlyRevenue = Enumerable.Range(firstHour, lastHour - firstHour + 1)
            .Select(hour => new AdminHourlyRevenueDto
            {
                Hour = hour,
                HourLabel = $"{hour:00}h",
                Revenue = revenueByHour.GetValueOrDefault(hour)
            })
            .ToList();

        var categoryDistribution = await db.MenuCategories
            .AsNoTracking()
            .Where(category => category.IsActive && !category.IsDeleted)
            .OrderBy(category => category.DisplayOrder)
            .ThenBy(category => category.CategoryName)
            .Select(category => new AdminCategoryDistributionDto
            {
                CategoryName = category.CategoryName,
                ItemCount = category.MenuItems.Count(item => item.IsActive && !item.IsDeleted)
            })
            .Where(category => category.ItemCount > 0)
            .ToListAsync();

        var stockWarnings = await db.DailyMenuStocks
            .AsNoTracking()
            .Include(stock => stock.MenuItem)
            .Where(stock => stock.StockDate == today && stock.RemainingQuantity <= 5)
            .Where(stock => stock.MenuItem.IsActive && !stock.MenuItem.IsDeleted)
            .OrderBy(stock => stock.RemainingQuantity)
            .ThenBy(stock => stock.MenuItem.ItemName)
            .Take(8)
            .Select(stock => new AdminStockWarningDto
            {
                ItemName = stock.MenuItem.ItemName,
                RemainingQuantity = stock.RemainingQuantity
            })
            .ToListAsync();

        return new AdminDashboardDto
        {
            CategoryCount = await db.MenuCategories.CountAsync(x => !x.IsDeleted && x.IsActive),
            MenuItemCount = await db.MenuItems.CountAsync(x => !x.IsDeleted && x.IsActive),
            AvailableItemCount = await db.MenuItems.CountAsync(x => !x.IsDeleted && x.IsActive && x.IsAvailable),
            TableCount = await db.RestaurantTables.CountAsync(x => x.IsActive),
            ServingTableCount = await db.RestaurantTables.CountAsync(x => x.Status != TableStatus.EMPTY),
            UserCount = await db.Users.CountAsync(x => x.IsActive),
            TodayRevenue = paidBillsToday.Sum(x => x.FinalAmount),
            PaidBillCount = paidBillsToday.Count,
            NewFeedbackCount = await db.CustomerFeedbacks.CountAsync(x => x.CreatedAt >= today && x.CreatedAt < tomorrow),
            OutOfStockCount = await db.DailyMenuStocks.CountAsync(x => x.StockDate == today && x.RemainingQuantity <= 0),
            LowStockCount = await db.DailyMenuStocks.CountAsync(x => x.StockDate == today && x.RemainingQuantity > 0 && x.RemainingQuantity <= 5),
            BestSellers = bestSellers,
            StockWarnings = stockWarnings,
            HourlyRevenue = hourlyRevenue,
            CategoryDistribution = categoryDistribution
        };
    }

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
                DefaultDailyQuantity = x.DefaultDailyQuantity,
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
            DefaultDailyQuantity = request.DefaultDailyQuantity,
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
        item.DefaultDailyQuantity = request.DefaultDailyQuantity;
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

    public async Task<IReadOnlyList<AdminDailyStockDto>> GetTodayStocksAsync()
    {
        await EnsureTodayStocksAsync();
        var today = DateTime.Today;

        return await db.DailyMenuStocks
            .AsNoTracking()
            .Include(stock => stock.MenuItem)
                .ThenInclude(item => item.Category)
            .Where(stock => stock.StockDate == today)
            .Where(stock => !stock.MenuItem.IsDeleted && !stock.MenuItem.Category.IsDeleted)
            .OrderBy(stock => stock.MenuItem.Category.DisplayOrder)
            .ThenBy(stock => stock.MenuItem.ItemName)
            .Select(stock => new AdminDailyStockDto
            {
                StockId = stock.StockId,
                ItemId = stock.MenuItemId,
                CategoryName = stock.MenuItem.Category.CategoryName,
                ItemName = stock.MenuItem.ItemName,
                DefaultDailyQuantity = stock.MenuItem.DefaultDailyQuantity,
                OpeningQuantity = stock.OpeningQuantity,
                RemainingQuantity = stock.RemainingQuantity
            })
            .ToListAsync();
    }

    public async Task UpdateTodayStockAsync(long itemId, UpdateDailyStockRequest request)
    {
        if (request.RemainingQuantity > request.OpeningQuantity)
        {
            throw new ArgumentException("Số suất còn lại không được lớn hơn số suất đầu ngày.");
        }

        var item = await db.MenuItems.SingleOrDefaultAsync(x => x.ItemId == itemId && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Không tìm thấy món cần cập nhật kho.");

        var today = DateTime.Today;
        var stock = await db.DailyMenuStocks.SingleOrDefaultAsync(x => x.MenuItemId == itemId && x.StockDate == today);
        if (stock == null)
        {
            stock = new DailyMenuStock
            {
                MenuItemId = itemId,
                StockDate = today,
                CreatedAt = DateTime.Now
            };
            db.DailyMenuStocks.Add(stock);
        }

        item.DefaultDailyQuantity = request.DefaultDailyQuantity;
        item.UpdatedAt = DateTime.Now;
        stock.OpeningQuantity = request.OpeningQuantity;
        stock.RemainingQuantity = request.RemainingQuantity;
        stock.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AdminFeedbackDto>> GetFeedbacksAsync()
        => await db.CustomerFeedbacks
            .AsNoTracking()
            .Include(feedback => feedback.Bill)
            .OrderByDescending(feedback => feedback.CreatedAt)
            .Select(feedback => new AdminFeedbackDto
            {
                FeedbackId = feedback.FeedbackId,
                BillCode = feedback.Bill != null ? feedback.Bill.BillCode : string.Empty,
                TableName = feedback.TableNameSnapshot ?? string.Empty,
                CustomerName = feedback.CustomerName ?? string.Empty,
                CustomerPhone = feedback.CustomerPhone ?? string.Empty,
                Rating = feedback.Rating,
                Comment = feedback.Comment,
                CreatedAt = feedback.CreatedAt
            })
            .ToListAsync();

    public async Task<IReadOnlyList<AdminPaidBillDto>> GetPaidBillsAsync(
        DateTime fromDate,
        DateTime toDate,
        string? search = null)
    {
        var from = fromDate.Date;
        var toExclusive = toDate.Date.AddDays(1);
        var normalizedSearch = search?.Trim();

        var query = db.Bills
            .AsNoTracking()
            .Include(bill => bill.Payment)
                .ThenInclude(payment => payment!.ConfirmedByUser)
            .Include(bill => bill.CustomerFeedbacks)
            .Include(bill => bill.Session)
                .ThenInclude(session => session.Table)
            .Where(bill => bill.PaymentStatus == PaymentStatus.PAID)
            .Where(bill => bill.PaidAt >= from && bill.PaidAt < toExclusive);

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(bill =>
                bill.BillCode.Contains(normalizedSearch)
                || bill.Session.Table.TableName.Contains(normalizedSearch)
                || (bill.Session.CustomerNameSnapshot != null && bill.Session.CustomerNameSnapshot.Contains(normalizedSearch))
                || (bill.Session.CustomerPhoneSnapshot != null && bill.Session.CustomerPhoneSnapshot.Contains(normalizedSearch)));
        }

        var bills = await query
            .OrderByDescending(bill => bill.PaidAt)
            .ThenByDescending(bill => bill.BillId)
            .Take(500)
            .ToListAsync();

        return bills.Select(bill => new AdminPaidBillDto
        {
            BillId = bill.BillId,
            SessionId = checked((int)bill.SessionId),
            BillCode = bill.BillCode,
            TableName = bill.Session.Table.TableName,
            CustomerName = bill.Session.CustomerNameSnapshot ?? "Khách lẻ",
            CustomerPhone = bill.Session.CustomerPhoneSnapshot ?? string.Empty,
            PaidAt = bill.PaidAt ?? bill.Payment?.ConfirmedAt ?? bill.UpdatedAt ?? bill.CreatedAt,
            PaymentMethod = bill.Payment?.PaymentMethod ?? string.Empty,
            FinalAmount = bill.FinalAmount,
            CashierName = bill.Payment?.ConfirmedByUser?.FullName ?? string.Empty,
            FeedbackRating = bill.CustomerFeedbacks
                .OrderByDescending(feedback => feedback.CreatedAt)
                .Select(feedback => (byte?)feedback.Rating)
                .FirstOrDefault()
        }).ToList();
    }

    public async Task<IReadOnlyList<RevenueReportLineDto>> GetRevenueReportAsync(DateTime? fromDate, DateTime? toDate)
    {
        var from = (fromDate ?? DateTime.Today).Date;
        var toExclusive = (toDate ?? DateTime.Today).Date.AddDays(1);

        var bills = await db.Bills
            .AsNoTracking()
            .Include(bill => bill.Payment)
            .Include(bill => bill.Session)
                .ThenInclude(session => session.Table)
            .Include(bill => bill.Session)
                .ThenInclude(session => session.Orders)
                    .ThenInclude(order => order.OrderItems)
            .Where(bill => bill.PaymentStatus == PaymentStatus.PAID && bill.PaidAt >= from && bill.PaidAt < toExclusive)
            .OrderByDescending(bill => bill.PaidAt)
            .ToListAsync();

        return bills
            .SelectMany(bill =>
            {
                var lines = bill.Session.Orders
                    .OrderBy(order => order.OrderedAt)
                    .SelectMany(order => order.OrderItems)
                    .Where(item => item.PrepStatus != PrepStatus.CANCELLED)
                    .ToList();
                var money = BillingCalculator.Calculate(lines.Sum(item => item.UnitPriceSnapshot * item.Quantity));

                return lines.Select(item => new RevenueReportLineDto
                {
                    BillCode = bill.BillCode,
                    TableName = bill.Session.Table.TableName,
                    PaidAt = bill.PaidAt,
                    PaymentMethod = bill.Payment?.PaymentMethod ?? string.Empty,
                    ItemName = item.ItemNameSnapshot,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPriceSnapshot,
                    LineTotal = item.UnitPriceSnapshot * item.Quantity,
                    SubtotalAmount = money.SubtotalAmount,
                    ServiceFeeAmount = money.ServiceFeeAmount,
                    TaxAmount = money.TaxAmount,
                    FinalAmount = bill.FinalAmount
                });
            })
            .ToList();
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

    private async Task EnsureTodayStocksAsync()
    {
        var today = DateTime.Today;
        var existingItemIds = await db.DailyMenuStocks
            .Where(stock => stock.StockDate == today)
            .Select(stock => stock.MenuItemId)
            .ToListAsync();
        var existingSet = existingItemIds.ToHashSet();

        var missingItems = await db.MenuItems
            .Where(item => item.IsActive && !item.IsDeleted)
            .Where(item => !existingSet.Contains(item.ItemId))
            .Select(item => new
            {
                item.ItemId,
                item.DefaultDailyQuantity
            })
            .ToListAsync();

        if (missingItems.Count == 0)
        {
            return;
        }

        var now = DateTime.Now;
        foreach (var item in missingItems)
        {
            var quantity = Math.Max(0, item.DefaultDailyQuantity);
            db.DailyMenuStocks.Add(new DailyMenuStock
            {
                MenuItemId = item.ItemId,
                StockDate = today,
                OpeningQuantity = quantity,
                RemainingQuantity = quantity,
                CreatedAt = now
            });
        }

        await db.SaveChangesAsync();
    }
}
