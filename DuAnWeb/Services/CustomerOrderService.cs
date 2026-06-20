using System.Data;
using DuAnWeb.Data;
using DuAnWeb.Models.Entities;
using DuAnWeb.Models.Enums;
using DuAnWeb.Models.ViewModels.Customer;
using DuAnWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Services;

public class CustomerOrderService(ApplicationDbContext db) : ICustomerOrderService
{
    public CustomerQrInfo? GetQrInfo(string? qrToken)
    {
        var table = FindActiveTable(qrToken);
        return table == null
            ? null
            : new CustomerQrInfo
            {
                TableId = table.TableId,
                TableName = table.TableName,
                QrToken = table.QrToken.ToString()
            };
    }

    public CustomerTableAccessResult ValidateTableAccess(string? qrToken, string phone)
    {
        var table = FindActiveTable(qrToken);
        if (table == null)
        {
            return new CustomerTableAccessResult
            {
                Success = false,
                Message = "QR không hợp lệ hoặc bàn đã ngừng hoạt động."
            };
        }

        var normalizedPhone = phone.Trim();
        var sessionPhone = db.DiningSessions
            .AsNoTracking()
            .Where(session => session.TableId == table.TableId && session.ClosedAt == null)
            .Select(session => session.CustomerPhoneSnapshot)
            .FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(sessionPhone)
            && !string.Equals(sessionPhone.Trim(), normalizedPhone, StringComparison.OrdinalIgnoreCase))
        {
            return new CustomerTableAccessResult
            {
                Success = false,
                Message = $"Số điện thoại không khớp với phiên đang hoạt động của {table.TableName}. Vui lòng kiểm tra lại đúng bàn của bạn."
            };
        }

        return new CustomerTableAccessResult { Success = true };
    }

    public CustomerHomeViewModel? OpenCustomerMenu(string? qrToken)
    {
        var table = FindActiveTable(qrToken);
        if (table == null)
        {
            return null;
        }

        var session = GetOrCreateOpenSession(table);
        var menuItems = GetAvailableMenuItems();

        return new CustomerHomeViewModel
        {
            TableId = table.TableId,
            TableName = table.TableName,
            QrToken = table.QrToken.ToString(),
            SessionId = ToIntSessionId(session.SessionId),
            Categories = GetCategories(menuItems),
            MenuItems = menuItems,
            CustomerName = session.CustomerNameSnapshot,
            CustomerPhone = session.CustomerPhoneSnapshot
        };
    }

    public CustomerHomeViewModel GetMenu()
    {
        var menuItems = GetAvailableMenuItems();
        return new CustomerHomeViewModel
        {
            Categories = GetCategories(menuItems),
            MenuItems = menuItems
        };
    }

    public CustomerHomeViewModel? GetCurrentSession(string? qrToken)
    {
        var table = FindActiveTable(qrToken);
        if (table == null)
        {
            return null;
        }

        var session = GetOpenSessionQuery()
            .AsNoTracking()
            .FirstOrDefault(x => x.TableId == table.TableId);

        if (session == null)
        {
            return null;
        }

        var menuItems = GetAvailableMenuItems();
        return new CustomerHomeViewModel
        {
            TableId = table.TableId,
            TableName = table.TableName,
            QrToken = table.QrToken.ToString(),
            SessionId = ToIntSessionId(session.SessionId),
            Categories = GetCategories(menuItems),
            MenuItems = menuItems,
            CustomerName = session.CustomerNameSnapshot,
            CustomerPhone = session.CustomerPhoneSnapshot
        };
    }

    public PlaceOrderResult PlaceOrder(PlaceOrderViewModel request)
    {
        var table = FindActiveTable(request.QrToken);
        if (table == null)
        {
            return new PlaceOrderResult
            {
                Success = false,
                Message = "QR không hợp lệ."
            };
        }

        var validItems = request.Items
            .Where(item => item.Quantity > 0)
            .GroupBy(item => item.MenuItemId)
            .Select(group => new CartItemViewModel
            {
                MenuItemId = group.Key,
                Quantity = group.Sum(item => item.Quantity)
            })
            .ToList();

        if (validItems.Count == 0)
        {
            return new PlaceOrderResult
            {
                Success = false,
                Message = "Giỏ hàng đang trống."
            };
        }

        var session = GetOpenSessionForOrder(table, request.SessionId) ?? GetOrCreateOpenSession(table);
        var requestedIds = validItems.Select(item => (long)item.MenuItemId).ToArray();
        var menuItems = db.MenuItems
            .Include(item => item.Category)
            .Where(item => requestedIds.Contains(item.ItemId))
            .Where(item => item.IsActive && item.IsAvailable && !item.IsDeleted)
            .ToDictionary(item => item.ItemId);

        var lines = validItems
            .Select(item => new
            {
                Cart = item,
                MenuItem = menuItems.GetValueOrDefault(item.MenuItemId)
            })
            .Where(item => item.MenuItem != null)
            .ToList();

        if (lines.Count == 0)
        {
            return new PlaceOrderResult
            {
                Success = false,
                Message = "Món trong giỏ hàng không tồn tại hoặc đã hết."
            };
        }

        var now = DateTime.Now;
        var nextOrderNo = session.Orders.Count == 0 ? 1 : session.Orders.Max(order => order.OrderNo) + 1;
        var order = new Order
        {
            SessionId = session.SessionId,
            OrderNo = nextOrderNo,
            OrderedAt = now,
            OrderSource = "CUSTOMER_WEB",
            CreatedAt = now
        };

        foreach (var line in lines)
        {
            var menuItem = line.MenuItem!;
            order.OrderItems.Add(new OrderItem
            {
                MenuItemId = menuItem.ItemId,
                ItemNameSnapshot = menuItem.ItemName,
                UnitPriceSnapshot = menuItem.Price,
                Quantity = line.Cart.Quantity,
                PrepStatus = PrepStatus.PREPARING,
                CreatedAt = now
            });
        }

        db.Orders.Add(order);

        session.CustomerNameSnapshot = NormalizeOptional(request.CustomerName) ?? session.CustomerNameSnapshot;
        session.CustomerPhoneSnapshot = NormalizeOptional(request.PhoneNumber) ?? session.CustomerPhoneSnapshot;
        session.UpdatedAt = now;
        session.Table.Status = TableStatus.SERVING;
        session.Table.UpdatedAt = now;

        if (session.Bill?.PaymentStatus == PaymentStatus.PAYMENT_REQUESTED)
        {
            session.Bill.PaymentStatus = PaymentStatus.UNPAID;
            session.Bill.RequestedAt = null;
            session.Bill.UpdatedAt = now;
        }

        db.SaveChanges();

        return new PlaceOrderResult
        {
            Success = true,
            Message = "Đặt món thành công.",
            SessionId = ToIntSessionId(session.SessionId),
            OrderId = ToIntSessionId(order.OrderId),
            Total = order.OrderItems.Sum(item => item.UnitPriceSnapshot * item.Quantity)
        };
    }

    public OrderHistoryViewModel? GetOrderHistory(int sessionId)
    {
        var session = GetSessionForDisplay(sessionId);
        if (session == null)
        {
            return null;
        }

        var paidBills = string.IsNullOrWhiteSpace(session.CustomerPhoneSnapshot)
            ? new List<CustomerPaidBillSummaryViewModel>()
            : db.Bills
                .AsNoTracking()
                .Include(bill => bill.Session)
                    .ThenInclude(paidSession => paidSession.Table)
                .Include(bill => bill.Payment)
                .Where(bill => bill.PaymentStatus == PaymentStatus.PAID)
                .Where(bill => bill.Session.CustomerPhoneSnapshot == session.CustomerPhoneSnapshot)
                .Where(bill => bill.SessionId != session.SessionId)
                .OrderByDescending(bill => bill.PaidAt ?? bill.Payment!.ConfirmedAt)
                .Take(10)
                .AsEnumerable()
                .Select(bill => new CustomerPaidBillSummaryViewModel
                {
                    SessionId = ToIntSessionId(bill.SessionId),
                    BillCode = bill.BillCode,
                    TableName = bill.Session.Table.TableName,
                    PaidAt = bill.PaidAt ?? bill.Payment?.ConfirmedAt ?? bill.UpdatedAt ?? bill.CreatedAt,
                    FinalAmount = bill.FinalAmount,
                    PaymentMethod = bill.Payment?.PaymentMethod ?? string.Empty
                })
                .ToList();

        return new OrderHistoryViewModel
        {
            SessionId = ToIntSessionId(session.SessionId),
            TableName = session.Table.TableName,
            QrToken = session.Table.QrToken.ToString(),
            IsPaid = session.Bill?.PaymentStatus == PaymentStatus.PAID || session.Bill?.Payment != null,
            BillCode = session.Bill?.BillCode,
            PaidAt = session.Bill?.PaidAt ?? session.Bill?.Payment?.ConfirmedAt,
            FinalAmount = session.Bill?.FinalAmount,
            PaidBills = paidBills,
            Orders = session.Orders
                .OrderByDescending(order => order.OrderedAt)
                .Select(ToOrderViewModel)
                .ToList()
        };
    }

    public BillViewModel? GetBill(int sessionId)
    {
        var session = GetSessionForDisplay(sessionId);
        return session == null ? null : ToBillViewModel(session);
    }

    public RequestPaymentResult RequestPayment(int sessionId)
    {
        var session = GetSessionForDisplay(sessionId);
        if (session == null || session.ClosedAt != null)
        {
            return new RequestPaymentResult
            {
                Success = false,
                Message = "Không tìm thấy session đang phục vụ."
            };
        }

        var orderItems = session.Orders
            .SelectMany(order => order.OrderItems)
            .Where(item => item.PrepStatus != PrepStatus.CANCELLED)
            .ToList();

        if (orderItems.Count == 0)
        {
            return new RequestPaymentResult
            {
                Success = false,
                Message = "Bill chưa có món để thanh toán."
            };
        }

        var now = DateTime.Now;
        var money = BillingCalculator.Calculate(orderItems.Sum(item => item.UnitPriceSnapshot * item.Quantity));
        var bill = session.Bill ?? new Bill
        {
            SessionId = session.SessionId,
            BillCode = CreateBillCode(session.SessionId, now),
            CreatedAt = now
        };

        bill.SubtotalAmount = money.SubtotalAmount;
        bill.DiscountAmount = 0;
        bill.FinalAmount = money.FinalAmount;
        bill.PaymentStatus = PaymentStatus.PAYMENT_REQUESTED;
        bill.RequestedAt = now;
        bill.UpdatedAt = now;

        if (session.Bill == null)
        {
            db.Bills.Add(bill);
        }

        session.Table.Status = TableStatus.PAYMENT_REQUESTED;
        session.Table.UpdatedAt = now;
        session.UpdatedAt = now;

        db.SaveChanges();

        return new RequestPaymentResult
        {
            Success = true,
            Message = "Đã gửi yêu cầu thanh toán.",
            RequestedAt = now
        };
    }

    private DiningSession GetOrCreateOpenSession(RestaurantTable table)
    {
        var session = GetOpenSessionQuery()
            .FirstOrDefault(item => item.TableId == table.TableId);

        if (session != null)
        {
            return session;
        }

        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);

        session = GetOpenSessionQuery()
            .FirstOrDefault(item => item.TableId == table.TableId);

        if (session != null)
        {
            transaction.Commit();
            return session;
        }

        var now = DateTime.Now;
        var newSession = new DiningSession
        {
            TableId = table.TableId,
            SessionCode = CreateSessionCode(table, now),
            OpenedAt = now,
            OpenedSource = "QR_CUSTOMER",
            CreatedAt = now
        };

        table.Status = TableStatus.SERVING;
        table.UpdatedAt = now;
        db.DiningSessions.Add(newSession);

        try
        {
            db.SaveChanges();
            transaction.Commit();
        }
        catch (DbUpdateException)
        {
            transaction.Rollback();
            db.ChangeTracker.Clear();
            var existingSession = GetOpenSessionQuery()
                .FirstOrDefault(item => item.TableId == table.TableId);
            if (existingSession != null)
            {
                return existingSession;
            }

            throw;
        }

        return GetOpenSessionQuery().Single(item => item.SessionId == newSession.SessionId);
    }

    private DiningSession? GetOpenSessionForOrder(RestaurantTable table, int sessionId)
    {
        var query = GetOpenSessionQuery().Where(session => session.TableId == table.TableId);
        if (sessionId > 0)
        {
            return query.FirstOrDefault(session => session.SessionId == sessionId) ?? query.FirstOrDefault();
        }

        return query.FirstOrDefault();
    }

    private DiningSession? GetSessionForDisplay(int sessionId)
    {
        return db.DiningSessions
            .AsNoTracking()
            .Include(session => session.Table)
            .Include(session => session.Bill)
                .ThenInclude(bill => bill!.Payment)
                    .ThenInclude(payment => payment!.ConfirmedByUser)
            .Include(session => session.Bill)
                .ThenInclude(bill => bill!.CustomerFeedbacks)
            .Include(session => session.Orders)
                .ThenInclude(order => order.OrderItems)
            .FirstOrDefault(session => session.SessionId == sessionId);
    }

    private IQueryable<DiningSession> GetOpenSessionQuery()
    {
        return db.DiningSessions
            .Include(session => session.Table)
            .Include(session => session.Bill)
                .ThenInclude(bill => bill!.Payment)
                    .ThenInclude(payment => payment!.ConfirmedByUser)
            .Include(session => session.Bill)
                .ThenInclude(bill => bill!.CustomerFeedbacks)
            .Include(session => session.Orders)
                .ThenInclude(order => order.OrderItems)
            .Where(session => session.ClosedAt == null);
    }

    private RestaurantTable? FindActiveTable(string? qrToken)
    {
        var normalizedQrToken = NormalizeQrToken(qrToken);
        if (normalizedQrToken == null)
        {
            return null;
        }

        if (Guid.TryParse(normalizedQrToken, out var parsedGuid))
        {
            return db.RestaurantTables.SingleOrDefault(table => table.QrToken == parsedGuid && table.IsActive);
        }

        var tableCode = ResolveTableCode(normalizedQrToken);
        return tableCode == null
            ? null
            : db.RestaurantTables.SingleOrDefault(table => table.TableCode == tableCode && table.IsActive);
    }

    private List<MenuItemCardViewModel> GetAvailableMenuItems()
    {
        return db.MenuItems
            .AsNoTracking()
            .Include(item => item.Category)
            .Where(item => item.IsActive && item.IsAvailable && !item.IsDeleted)
            .Where(item => item.Category.IsActive && !item.Category.IsDeleted)
            .OrderBy(item => item.Category.DisplayOrder)
            .ThenBy(item => item.ItemName)
            .Select(item => new MenuItemCardViewModel
            {
                Id = ToIntSessionId(item.ItemId),
                Name = item.ItemName,
                Description = item.Description ?? string.Empty,
                Price = item.Price,
                CategoryName = item.Category.CategoryName,
                ImageUrl = item.ImageUrl,
                IsAvailable = item.IsAvailable
            })
            .ToList();
    }

    private static List<string> GetCategories(IEnumerable<MenuItemCardViewModel> menuItems)
    {
        return menuItems
            .Select(item => item.CategoryName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static CustomerOrderViewModel ToOrderViewModel(Order order)
    {
        return new CustomerOrderViewModel
        {
            OrderId = ToIntSessionId(order.OrderId),
            CreatedAt = order.OrderedAt,
            Items = order.OrderItems
                .Where(item => item.PrepStatus != PrepStatus.CANCELLED)
                .OrderBy(item => item.CreatedAt)
                .Select(item => new OrderLineViewModel
                {
                    ItemName = item.ItemNameSnapshot,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPriceSnapshot
                })
                .ToList()
        };
    }

    private static BillViewModel ToBillViewModel(DiningSession session)
    {
        var orders = session.Orders
            .OrderBy(order => order.OrderedAt)
            .Select(ToOrderViewModel)
            .ToList();
        var subtotal = orders.Sum(order => order.Total);
        var money = BillingCalculator.Calculate(subtotal);
        var bill = session.Bill;
        var payment = bill?.Payment;
        var feedback = bill?.CustomerFeedbacks
            .OrderByDescending(item => item.CreatedAt)
            .FirstOrDefault();
        var isPaid = bill?.PaymentStatus == PaymentStatus.PAID || payment != null;

        return new BillViewModel
        {
            BillId = bill?.BillId,
            TableId = session.TableId,
            SessionId = ToIntSessionId(session.SessionId),
            TableName = session.Table.TableName,
            SessionCode = session.SessionCode,
            OpenedAt = session.OpenedAt,
            QrToken = session.Table.QrToken.ToString(),
            BillCode = bill?.BillCode ?? $"SESSION-{session.SessionId}",
            SubtotalAmount = bill?.SubtotalAmount ?? money.SubtotalAmount,
            ServiceFeeAmount = money.ServiceFeeAmount,
            TaxAmount = money.TaxAmount,
            DiscountAmount = bill?.DiscountAmount ?? 0,
            FinalAmount = bill?.FinalAmount ?? money.FinalAmount,
            PaymentRequested = bill?.PaymentStatus == PaymentStatus.PAYMENT_REQUESTED,
            IsPaid = isPaid,
            RequestedAt = bill?.RequestedAt,
            PaidAt = bill?.PaidAt ?? payment?.ConfirmedAt,
            PaymentMethod = payment?.PaymentMethod,
            PaymentAmount = payment?.Amount,
            TransactionRef = payment?.TransactionRef,
            CashierName = payment?.ConfirmedByUser?.FullName,
            FeedbackToken = bill?.FeedbackToken,
            FeedbackExpiresAt = bill?.FeedbackExpiresAt,
            CanSubmitFeedback = isPaid &&
                bill?.FeedbackToken.HasValue == true &&
                feedback == null &&
                (!bill.FeedbackExpiresAt.HasValue || bill.FeedbackExpiresAt.Value >= DateTime.Now),
            FeedbackRating = feedback?.Rating,
            FeedbackComment = feedback?.Comment,
            FeedbackSubmittedAt = feedback?.CreatedAt,
            Orders = orders,
            CustomerName = session.CustomerNameSnapshot,
            CustomerPhone = session.CustomerPhoneSnapshot
        };
    }

    private static string? ResolveTableCode(string qrToken)
    {
        var normalized = qrToken.Trim().ToUpperInvariant();
        if (normalized.StartsWith("BAN-", StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith("TABLE-", StringComparison.OrdinalIgnoreCase))
        {
            var parts = normalized.Split('-', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 && int.TryParse(parts[1], out var number))
            {
                return $"T{number:D2}";
            }
        }

        if (normalized.StartsWith('T') && int.TryParse(normalized[1..], out var tableNumber))
        {
            return $"T{tableNumber:D2}";
        }

        return null;
    }

    private static string? NormalizeQrToken(string? qrToken)
        => string.IsNullOrWhiteSpace(qrToken) ? null : qrToken.Trim();

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string CreateSessionCode(RestaurantTable table, DateTime now)
        => $"S{now:yyMMddHHmmssfff}{table.TableId:D2}{Random.Shared.Next(1000, 9999)}";

    private static string CreateBillCode(long sessionId, DateTime now)
        => $"B{now:yyyyMMddHHmmss}-{sessionId}";

    private static int ToIntSessionId(long value)
        => value > int.MaxValue ? int.MaxValue : (int)value;

    public CustomerProfile? GetCustomerByPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;
        return db.CustomerProfiles.FirstOrDefault(c => c.PhoneNumber == phone && c.IsActive);
    }

    public CustomerHomeViewModel? IdentifyAndOpenMenu(string? qrToken, string phone, string name)
    {
        var table = FindActiveTable(qrToken);
        if (table == null)
        {
            return null;
        }

        var session = GetOrCreateOpenSession(table);

        if (!string.IsNullOrWhiteSpace(session.CustomerPhoneSnapshot)
            && !string.Equals(session.CustomerPhoneSnapshot.Trim(), phone.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var customer = db.CustomerProfiles.FirstOrDefault(c => c.PhoneNumber == phone);
        if (customer == null)
        {
            customer = new CustomerProfile
            {
                PhoneNumber = phone,
                DisplayName = name,
                CreatedAt = DateTime.Now,
                LastSeenAt = DateTime.Now
            };
            db.CustomerProfiles.Add(customer);
            db.SaveChanges();
        }
        else
        {
            customer.LastSeenAt = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(name) && customer.DisplayName != name)
            {
                customer.DisplayName = name;
                customer.UpdatedAt = DateTime.Now;
            }
            db.SaveChanges();
        }

        session.CustomerId = customer.CustomerId;
        session.CustomerPhoneSnapshot = customer.PhoneNumber;
        session.CustomerNameSnapshot = customer.DisplayName;
        session.UpdatedAt = DateTime.Now;
        db.SaveChanges();

        var menuItems = GetAvailableMenuItems();
        return new CustomerHomeViewModel
        {
            TableId = table.TableId,
            TableName = table.TableName,
            QrToken = table.QrToken.ToString(),
            SessionId = ToIntSessionId(session.SessionId),
            Categories = GetCategories(menuItems),
            MenuItems = menuItems,
            CustomerName = customer.DisplayName,
            CustomerPhone = customer.PhoneNumber
        };
    }
}
