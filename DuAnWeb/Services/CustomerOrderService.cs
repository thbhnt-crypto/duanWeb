using DuAnWeb.Models.ViewModels.Customer;
using DuAnWeb.Services.Interfaces;

namespace DuAnWeb.Services;

public class CustomerOrderService : ICustomerOrderService
{
    private readonly object _storeLock = new();
    private int _nextSessionId = 1000;
    private int _nextOrderId = 5000;
    private readonly Dictionary<int, CustomerSessionSeed> _sessionsById = new();

    private readonly IReadOnlyDictionary<string, CustomerTableSeed> _tablesByQrToken =
        new Dictionary<string, CustomerTableSeed>(StringComparer.OrdinalIgnoreCase)
        {
            ["ban-01"] = new(1, "Ban 01"),
            ["table-01"] = new(1, "Ban 01"),
            ["ban-02"] = new(2, "Ban 02")
        };

    private readonly List<MenuItemCardViewModel> _menuItems =
    [
        new()
        {
            Id = 1,
            Name = "Com chien hai san",
            Description = "Com chien voi tom, muc va rau cu.",
            Price = 65000,
            CategoryName = "Mon chinh"
        },
        new()
        {
            Id = 2,
            Name = "Pho bo",
            Description = "Pho bo nong voi nuoc dung dam vi.",
            Price = 55000,
            CategoryName = "Mon chinh"
        },
        new()
        {
            Id = 3,
            Name = "Tra dao",
            Description = "Tra dao mat, dung kem lat dao tuoi.",
            Price = 30000,
            CategoryName = "Do uong"
        },
        new()
        {
            Id = 4,
            Name = "Ca phe sua",
            Description = "Ca phe sua da dam vi.",
            Price = 28000,
            CategoryName = "Do uong"
        },
        new()
        {
            Id = 5,
            Name = "Goi cuon",
            Description = "Goi cuon tom thit kem nuoc cham.",
            Price = 42000,
            CategoryName = "Khai vi"
        }
    ];

    public CustomerHomeViewModel? OpenCustomerMenu(string? qrToken)
    {
        var normalizedQrToken = NormalizeQrToken(qrToken);

        if (normalizedQrToken is null ||
            !_tablesByQrToken.TryGetValue(normalizedQrToken, out var table))
        {
            return null;
        }

        var session = OpenSession(normalizedQrToken, table);

        return new CustomerHomeViewModel
        {
            TableId = table.Id,
            TableName = table.Name,
            QrToken = normalizedQrToken,
            SessionId = session.Id,
            Categories = _menuItems
                .Select(item => item.CategoryName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(category => category)
                .ToList(),
            MenuItems = _menuItems
        };
    }

    public CustomerHomeViewModel GetMenu()
    {
        return new CustomerHomeViewModel
        {
            Categories = GetCategories(),
            MenuItems = _menuItems
        };
    }

    public CustomerHomeViewModel? GetCurrentSession(string? qrToken)
    {
        var normalizedQrToken = NormalizeQrToken(qrToken);

        if (normalizedQrToken is null ||
            !_tablesByQrToken.TryGetValue(normalizedQrToken, out var table))
        {
            return null;
        }

        lock (_storeLock)
        {
            var session = _sessionsById.Values.FirstOrDefault(item =>
                string.Equals(item.QrToken, normalizedQrToken, StringComparison.OrdinalIgnoreCase));

            return session is null
                ? null
                : new CustomerHomeViewModel
                {
                    TableId = table.Id,
                    TableName = table.Name,
                    QrToken = normalizedQrToken,
                    SessionId = session.Id,
                    Categories = GetCategories(),
                    MenuItems = _menuItems
                };
        }
    }

    public PlaceOrderResult PlaceOrder(PlaceOrderViewModel request)
    {
        var normalizedQrToken = NormalizeQrToken(request.QrToken);

        if (normalizedQrToken is null ||
            !_tablesByQrToken.TryGetValue(normalizedQrToken, out var table))
        {
            return new PlaceOrderResult
            {
                Success = false,
                Message = "QR khong hop le."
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
                Message = "Gio hang dang trong."
            };
        }

        lock (_storeLock)
        {
            var session = GetSessionForOrder(request.SessionId, normalizedQrToken, table);
            var lines = validItems
                .Select(CreateOrderLine)
                .Where(line => line is not null)
                .Cast<OrderLineViewModel>()
                .ToList();

            if (lines.Count == 0)
            {
                return new PlaceOrderResult
                {
                    Success = false,
                    Message = "Mon trong gio hang khong ton tai."
                };
            }

            var order = new CustomerOrderSeed
            {
                Id = _nextOrderId++,
                CreatedAt = DateTime.Now,
                CustomerName = request.CustomerName?.Trim(),
                PhoneNumber = request.PhoneNumber?.Trim(),
                Items = lines
            };

            session.Orders.Add(order);
            session.PaymentRequested = false;
            session.RequestedAt = null;

            return new PlaceOrderResult
            {
                Success = true,
                Message = "Dat mon thanh cong.",
                SessionId = session.Id,
                OrderId = order.Id,
                Total = order.Items.Sum(item => item.LineTotal)
            };
        }
    }

    public OrderHistoryViewModel? GetOrderHistory(int sessionId)
    {
        lock (_storeLock)
        {
            if (!_sessionsById.TryGetValue(sessionId, out var session))
            {
                return null;
            }

            return new OrderHistoryViewModel
            {
                SessionId = session.Id,
                TableName = session.TableName,
                QrToken = session.QrToken,
                Orders = session.Orders
                    .Select(ToOrderViewModel)
                    .OrderByDescending(order => order.CreatedAt)
                    .ToList()
            };
        }
    }

    public BillViewModel? GetBill(int sessionId)
    {
        lock (_storeLock)
        {
            return _sessionsById.TryGetValue(sessionId, out var session)
                ? ToBillViewModel(session)
                : null;
        }
    }

    public RequestPaymentResult RequestPayment(int sessionId)
    {
        lock (_storeLock)
        {
            if (!_sessionsById.TryGetValue(sessionId, out var session))
            {
                return new RequestPaymentResult
                {
                    Success = false,
                    Message = "Khong tim thay session."
                };
            }

            if (session.Orders.Count == 0)
            {
                return new RequestPaymentResult
                {
                    Success = false,
                    Message = "Bill chua co mon de thanh toan."
                };
            }

            session.PaymentRequested = true;
            session.RequestedAt = DateTime.Now;

            return new RequestPaymentResult
            {
                Success = true,
                Message = "Da gui yeu cau thanh toan.",
                RequestedAt = session.RequestedAt
            };
        }
    }

    private CustomerSessionSeed OpenSession(string qrToken, CustomerTableSeed table)
    {
        lock (_storeLock)
        {
            var session = _sessionsById.Values.FirstOrDefault(item =>
                string.Equals(item.QrToken, qrToken, StringComparison.OrdinalIgnoreCase));

            if (session is not null)
            {
                return session;
            }

            session = new CustomerSessionSeed
            {
                Id = _nextSessionId++,
                TableId = table.Id,
                TableName = table.Name,
                QrToken = qrToken
            };

            _sessionsById[session.Id] = session;
            return session;
        }
    }

    private CustomerSessionSeed GetSessionForOrder(int sessionId, string qrToken, CustomerTableSeed table)
    {
        return _sessionsById.TryGetValue(sessionId, out var existingSession) &&
            string.Equals(existingSession.QrToken, qrToken, StringComparison.OrdinalIgnoreCase)
                ? existingSession
                : OpenSession(qrToken, table);
    }

    private OrderLineViewModel? CreateOrderLine(CartItemViewModel cartItem)
    {
        var menuItem = _menuItems.FirstOrDefault(item => item.Id == cartItem.MenuItemId);

        if (menuItem is null)
        {
            return null;
        }

        return new OrderLineViewModel
        {
            ItemName = menuItem.Name,
            Quantity = cartItem.Quantity,
            UnitPrice = menuItem.Price
        };
    }

    private static CustomerOrderViewModel ToOrderViewModel(CustomerOrderSeed order)
    {
        return new CustomerOrderViewModel
        {
            OrderId = order.Id,
            CreatedAt = order.CreatedAt,
            Items = order.Items
        };
    }

    private static BillViewModel ToBillViewModel(CustomerSessionSeed session)
    {
        return new BillViewModel
        {
            TableId = session.TableId,
            SessionId = session.Id,
            TableName = session.TableName,
            QrToken = session.QrToken,
            PaymentRequested = session.PaymentRequested,
            RequestedAt = session.RequestedAt,
            Orders = session.Orders.Select(ToOrderViewModel).ToList()
        };
    }

    private List<string> GetCategories()
    {
        return _menuItems
            .Select(item => item.CategoryName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category)
            .ToList();
    }

    private static string? NormalizeQrToken(string? qrToken)
    {
        return string.IsNullOrWhiteSpace(qrToken) ? null : qrToken.Trim();
    }

    private sealed record CustomerTableSeed(int Id, string Name);

    private sealed class CustomerSessionSeed
    {
        public int Id { get; set; }

        public int TableId { get; set; }

        public string TableName { get; set; } = string.Empty;

        public string QrToken { get; set; } = string.Empty;

        public bool PaymentRequested { get; set; }

        public DateTime? RequestedAt { get; set; }

        public List<CustomerOrderSeed> Orders { get; set; } = new();
    }

    private sealed class CustomerOrderSeed
    {
        public int Id { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? CustomerName { get; set; }

        public string? PhoneNumber { get; set; }

        public List<OrderLineViewModel> Items { get; set; } = new();
    }
}
