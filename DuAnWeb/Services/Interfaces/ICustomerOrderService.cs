using DuAnWeb.Models.ViewModels.Customer;

namespace DuAnWeb.Services.Interfaces;

public interface ICustomerOrderService
{
    CustomerHomeViewModel? OpenCustomerMenu(string? qrToken);

    CustomerHomeViewModel GetMenu();

    CustomerHomeViewModel? GetCurrentSession(string? qrToken);

    PlaceOrderResult PlaceOrder(PlaceOrderViewModel request);

    OrderHistoryViewModel? GetOrderHistory(int sessionId);

    BillViewModel? GetBill(int sessionId);

    RequestPaymentResult RequestPayment(int sessionId);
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
