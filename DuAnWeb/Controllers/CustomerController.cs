using DuAnWeb.Models.ViewModels.Customer;
using DuAnWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DuAnWeb.Controllers;

public class CustomerController : Controller
{
    private readonly ICustomerOrderService _customerOrderService;

    public CustomerController(ICustomerOrderService customerOrderService)
    {
        _customerOrderService = customerOrderService;
    }

    [HttpGet]
    public IActionResult Index(string? qrToken)
    {
        var model = _customerOrderService.OpenCustomerMenu(qrToken);

        if (model is null)
        {
            return View("InvalidQr");
        }

        return View(model);
    }

    [HttpPost]
    public IActionResult PlaceOrder([FromBody] PlaceOrderViewModel request)
    {
        if (request is null)
        {
            return BadRequest(new { success = false, message = "Du lieu dat mon khong hop le." });
        }

        var result = _customerOrderService.PlaceOrder(request);

        if (!result.Success)
        {
            return BadRequest(new { success = false, result.Message });
        }

        return Json(new
        {
            success = true,
            result.Message,
            sessionId = result.SessionId,
            orderId = result.OrderId,
            total = result.Total,
            historyUrl = Url.Action(nameof(OrderHistory), new { sessionId = result.SessionId }),
            billUrl = Url.Action(nameof(Bill), new { sessionId = result.SessionId })
        });
    }

    [HttpGet]
    public IActionResult OrderHistory(int sessionId)
    {
        var model = _customerOrderService.GetOrderHistory(sessionId);

        if (model is null)
        {
            return View("InvalidQr");
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult Bill(int sessionId)
    {
        var model = _customerOrderService.GetBill(sessionId);

        if (model is null)
        {
            return View("InvalidQr");
        }

        return View(model);
    }

    [HttpPost]
    public IActionResult RequestPayment(int sessionId)
    {
        var result = _customerOrderService.RequestPayment(sessionId);

        if (!result.Success)
        {
            return BadRequest(new { success = false, result.Message });
        }

        return Json(new
        {
            success = true,
            result.Message,
            requestedAt = result.RequestedAt?.ToString("HH:mm dd/MM/yyyy")
        });
    }
}
