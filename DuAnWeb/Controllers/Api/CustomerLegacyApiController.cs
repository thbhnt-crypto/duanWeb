using DuAnWeb.Models.ViewModels.Customer;
using DuAnWeb.Services;
using DuAnWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DuAnWeb.Controllers.Api;

[ApiController]
public class CustomerLegacyApiController : ControllerBase
{
    private readonly ICustomerOrderService _customerOrderService;

    public CustomerLegacyApiController(ICustomerOrderService customerOrderService)
    {
        _customerOrderService = customerOrderService;
    }

    [HttpGet("api/qr/{qrToken}")]
    public IActionResult GetTableByQrToken(string qrToken)
    {
        var menu = _customerOrderService.OpenCustomerMenu(qrToken);

        if (menu is null)
        {
            return NotFound(ApiResponse.Fail("QR token khong hop le."));
        }

        return Ok(ApiResponse.Ok(new
        {
            tableId = menu.TableId,
            tableCode = $"T{menu.TableId:00}",
            tableName = menu.TableName,
            qrToken = menu.QrToken
        }));
    }

    [HttpGet("api/menu")]
    public IActionResult GetFullMenu()
    {
        var menu = _customerOrderService.GetMenu();

        return Ok(ApiResponse.Ok(new
        {
            categories = menu.Categories.Select((name, index) => new
            {
                categoryId = index + 1,
                categoryName = name
            }),
            items = menu.MenuItems.Select(item => new
            {
                itemId = item.Id,
                categoryId = menu.Categories.FindIndex(category =>
                    string.Equals(category, item.CategoryName, StringComparison.OrdinalIgnoreCase)) + 1,
                categoryName = item.CategoryName,
                itemName = item.Name,
                description = item.Description,
                price = item.Price,
                imageUrl = item.ImageUrl,
                isAvailable = item.IsAvailable,
                isBestSeller = item.IsBestSeller
            })
        }));
    }

    [HttpGet("api/customer/session/current")]
    public IActionResult GetCurrentSession([FromQuery] string qrToken)
    {
        var menu = _customerOrderService.OpenCustomerMenu(qrToken);

        if (menu is null)
        {
            return BadRequest(ApiResponse.Fail("QR token khong hop le."));
        }

        return Ok(ApiResponse.Ok(new
        {
            tableId = menu.TableId,
            tableCode = $"T{menu.TableId:00}",
            tableName = menu.TableName,
            sessionId = menu.SessionId,
            sessionCode = $"SS-{menu.SessionId}",
            customer = (object?)null
        }));
    }

    [HttpPost("api/orders")]
    public IActionResult PlaceOrder([FromBody] LegacyPlaceOrderRequest request)
    {
        var result = _customerOrderService.PlaceOrder(new PlaceOrderViewModel
        {
            QrToken = request.QrToken ?? string.Empty,
            SessionId = request.SessionId.HasValue ? (int)request.SessionId.Value : 0,
            Items = request.Items.Select(item => new CartItemViewModel
            {
                MenuItemId = (int)item.MenuItemId,
                Quantity = item.Quantity
            }).ToList()
        });

        if (!result.Success)
        {
            return BadRequest(ApiResponse.Fail(result.Message));
        }

        var bill = result.SessionId.HasValue
            ? _customerOrderService.GetBill(result.SessionId.Value)
            : null;
        var order = bill?.Orders.FirstOrDefault(item => item.OrderId == result.OrderId);

        return Ok(ApiResponse.Ok(ToLegacyOrder(order, result.SessionId ?? 0), result.Message));
    }

    [HttpPost("api/orders/payment-request")]
    public IActionResult RequestPayment([FromBody] LegacyPaymentRequest request)
    {
        var session = _customerOrderService.GetCurrentSession(request.QrToken);

        if (session is null)
        {
            return BadRequest(ApiResponse.Fail("QR token khong hop le."));
        }

        var result = _customerOrderService.RequestPayment(session.SessionId);

        if (!result.Success)
        {
            return BadRequest(ApiResponse.Fail(result.Message));
        }

        var bill = _customerOrderService.GetBill(session.SessionId);

        return Ok(ApiResponse.Ok(new
        {
            tableId = session.TableId,
            tableCode = $"T{session.TableId:00}",
            sessionId = session.SessionId,
            billId = bill?.SessionId ?? session.SessionId,
            billCode = $"B-{session.SessionId}",
            requestedAt = result.RequestedAt,
            message = result.Message
        }, result.Message));
    }

    [HttpGet("api/customer/orders/history")]
    public IActionResult GetOrderHistory([FromQuery] string qrToken)
    {
        var session = _customerOrderService.GetCurrentSession(qrToken);

        if (session is null)
        {
            return NotFound(ApiResponse.Fail("Khong tim thay du lieu ban."));
        }

        var history = _customerOrderService.GetOrderHistory(session.SessionId);

        return Ok(ApiResponse.Ok(new
        {
            tableId = session.TableId,
            tableCode = $"T{session.TableId:00}",
            sessionId = session.SessionId,
            orders = history?.Orders.Select(order => ToLegacyOrder(order, session.SessionId)).ToList() ?? []
        }));
    }

    [HttpGet("api/customer/bill/current")]
    public IActionResult GetCurrentBill([FromQuery] string qrToken, [FromQuery] int? sessionId)
    {
        var resolvedSessionId = sessionId ?? _customerOrderService.GetCurrentSession(qrToken)?.SessionId;

        if (!resolvedSessionId.HasValue)
        {
            return NotFound(ApiResponse.Fail("Khong tim thay du lieu ban."));
        }

        var bill = _customerOrderService.GetBill(resolvedSessionId.Value);

        if (bill is null)
        {
            return NotFound(ApiResponse.Fail("Khong tim thay bill."));
        }

        var money = BillingCalculator.Calculate(bill.Total);

        return Ok(ApiResponse.Ok(new
        {
            tableId = bill.TableId,
            tableCode = $"T{bill.TableId:00}",
            sessionId = bill.SessionId,
            billId = bill.SessionId,
            billCode = $"B-{bill.SessionId}",
            paymentStatus = bill.PaymentRequested ? "PAYMENT_REQUESTED" : "UNPAID",
            feedbackToken = (Guid?)null,
            feedbackExpiresAt = (DateTime?)null,
            subtotalAmount = money.SubtotalAmount,
            discountAmount = 0,
            finalAmount = money.FinalAmount,
            customer = (object?)null,
            orders = bill.Orders.Select(order => ToLegacyOrder(order, bill.SessionId)).ToList()
        }));
    }

    private static object ToLegacyOrder(CustomerOrderViewModel? order, int sessionId)
    {
        if (order is null)
        {
            return new
            {
                orderId = 0,
                sessionId,
                orderNo = 0,
                orderedAt = DateTime.Now,
                orderedAtUnixMs = DateTimeOffset.Now.ToUnixTimeMilliseconds(),
                orderedAtDisplay = DateTime.Now.ToString("HH:mm dd/MM/yyyy"),
                prepStatus = "PREPARING",
                subtotal = 0,
                items = Array.Empty<object>()
            };
        }

        return new
        {
            orderId = order.OrderId,
            sessionId,
            orderNo = order.OrderId,
            orderedAt = order.CreatedAt,
            orderedAtUnixMs = new DateTimeOffset(order.CreatedAt).ToUnixTimeMilliseconds(),
            orderedAtDisplay = order.CreatedAt.ToString("HH:mm dd/MM/yyyy"),
            prepStatus = "PREPARING",
            subtotal = order.Total,
            items = order.Items.Select((item, index) => new
            {
                orderItemId = order.OrderId * 100 + index + 1,
                menuItemId = 0,
                itemNameSnapshot = item.ItemName,
                unitPriceSnapshot = item.UnitPrice,
                quantity = item.Quantity,
                lineNote = (string?)null,
                prepStatus = "PREPARING"
            })
        };
    }
}

public sealed class LegacyPlaceOrderRequest
{
    public string? QrToken { get; set; }

    public long? SessionId { get; set; }

    public List<LegacyOrderItemRequest> Items { get; set; } = new();
}

public sealed class LegacyOrderItemRequest
{
    public long MenuItemId { get; set; }

    public int Quantity { get; set; }

    public string? LineNote { get; set; }
}

public sealed class LegacyPaymentRequest
{
    public string QrToken { get; set; } = string.Empty;
}

public sealed class ApiResponse
{
    public bool Success { get; init; }

    public string? Message { get; init; }

    public string? Code { get; init; }

    public object? Data { get; init; }

    public static ApiResponse Ok(object? data = null, string? message = null)
    {
        return new ApiResponse
        {
            Success = true,
            Message = message,
            Data = data
        };
    }

    public static ApiResponse Fail(string message, string? code = null)
    {
        return new ApiResponse
        {
            Success = false,
            Message = message,
            Code = code
        };
    }
}
