using DuAnWeb.Models.ViewModels.Customer;
using DuAnWeb.Models.Entities;

namespace DuAnWeb.Services.Interfaces;

public interface ICustomerOrderService
{
    CustomerHomeViewModel? OpenCustomerMenu(string? qrToken);

    CustomerQrInfo? GetQrInfo(string? qrToken);

    CustomerTableAccessResult ValidateTableAccess(string? qrToken, string phone);

    CustomerHomeViewModel GetMenu();

    CustomerHomeViewModel? GetCurrentSession(string? qrToken);

    PlaceOrderResult PlaceOrder(PlaceOrderViewModel request);

    OrderHistoryViewModel? GetOrderHistory(int sessionId);

    BillViewModel? GetBill(int sessionId);

    RequestPaymentResult RequestPayment(int sessionId);

    CustomerProfile? GetCustomerByPhone(string phone);

    CustomerHomeViewModel? IdentifyAndOpenMenu(string? qrToken, string phone, string name);
}

public sealed class CustomerQrInfo
{
    public int TableId { get; init; }

    public string TableName { get; init; } = string.Empty;

    public string QrToken { get; init; } = string.Empty;
}

public sealed class CustomerTableAccessResult
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;
}

public sealed class PlaceOrderResult
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public int? SessionId { get; init; }

    public int? OrderId { get; init; }

    public decimal Total { get; init; }
}

public sealed class RequestPaymentResult
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public DateTime? RequestedAt { get; init; }
}
