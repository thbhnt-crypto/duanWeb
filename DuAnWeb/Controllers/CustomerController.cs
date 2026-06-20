using DuAnWeb.Models.ViewModels.Customer;
using DuAnWeb.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;

namespace DuAnWeb.Controllers;

public class CustomerController : Controller
{
    private readonly ICustomerOrderService _customerOrderService;

    public CustomerController(ICustomerOrderService customerOrderService)
    {
        _customerOrderService = customerOrderService;
    }

    [HttpGet]
    public IActionResult Index(string? qrToken, bool scan = false)
    {
        if (string.IsNullOrWhiteSpace(qrToken))
        {
            return View("InvalidQr");
        }

        var qrInfo = _customerOrderService.GetQrInfo(qrToken);
        if (qrInfo is null)
        {
            return View("InvalidQr");
        }

        // QR links include scan=true, so every fresh QR scan must confirm phone again.
        // Internal navigation omits scan=true and may reuse the confirmed phone cookie.
        if (!scan)
        {
            var phone = Request.Cookies["customer_phone"];
            if (!string.IsNullOrWhiteSpace(phone))
            {
                var customer = _customerOrderService.GetCustomerByPhone(phone);
                if (customer != null)
                {
                    var model = _customerOrderService.IdentifyAndOpenMenu(qrInfo.QrToken, customer.PhoneNumber, customer.DisplayName);
                    if (model is not null)
                    {
                        RenewCustomerPhoneCookie(customer.PhoneNumber);
                        return View(model);
                    }
                }
            }
        }

        ViewData["CustomerQrToken"] = qrInfo.QrToken;
        ViewData["CustomerTableName"] = qrInfo.TableName;
        ViewData["HideNav"] = true;
        return View("Identify");
    }

    [HttpGet]
    public IActionResult Cart(string? qrToken)
    {
        if (string.IsNullOrWhiteSpace(qrToken))
        {
            return View("InvalidQr");
        }

        var phone = Request.Cookies["customer_phone"];
        if (string.IsNullOrWhiteSpace(phone))
        {
            return RedirectToAction(nameof(Index), new { qrToken });
        }

        var customer = _customerOrderService.GetCustomerByPhone(phone);
        if (customer == null)
        {
            return RedirectToAction(nameof(Index), new { qrToken });
        }

        var model = _customerOrderService.IdentifyAndOpenMenu(qrToken, customer.PhoneNumber, customer.DisplayName);
        if (model is null)
        {
            return RedirectToAction(nameof(Index), new { qrToken, scan = true });
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult CheckPhone(string phone)
    {
        var customer = _customerOrderService.GetCustomerByPhone(phone);
        if (customer != null)
        {
            return Json(new { exists = true, name = customer.DisplayName });
        }

        return Json(new { exists = false });
    }

    [HttpPost]
    public IActionResult Identify([FromBody] CustomerIdentifyRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Phone))
        {
            return BadRequest(new { success = false, message = "Số điện thoại không hợp lệ." });
        }

        var phone = request.Phone.Trim();
        var name = request.Name?.Trim() ?? string.Empty;

        var customer = _customerOrderService.GetCustomerByPhone(phone);
        if (customer == null && string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { success = false, message = "Vui lòng nhập họ và tên." });
        }

        var access = _customerOrderService.ValidateTableAccess(request.QrToken, phone);
        if (!access.Success)
        {
            return BadRequest(new { success = false, message = access.Message });
        }

        var displayName = string.IsNullOrWhiteSpace(name) ? (customer?.DisplayName ?? string.Empty) : name;
        var model = _customerOrderService.IdentifyAndOpenMenu(request.QrToken, phone, displayName);
        if (model == null)
        {
            return BadRequest(new { success = false, message = "Số điện thoại không khớp với phiên đang hoạt động của bàn này." });
        }

        RenewCustomerPhoneCookie(phone);

        return Json(new { success = true, redirectUrl = Url.Action(nameof(Index), new { qrToken = request.QrToken }) });
    }

    [HttpPost]
    public IActionResult PlaceOrder([FromBody] PlaceOrderViewModel request)
    {
        if (request is null)
        {
            return BadRequest(new { success = false, message = "Dữ liệu đặt món không hợp lệ." });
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

        if (model.IsPaid)
        {
            return RedirectToAction(nameof(CheckoutComplete), new { sessionId });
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

    [HttpGet]
    public IActionResult PaymentStatus(int sessionId)
    {
        var model = _customerOrderService.GetBill(sessionId);

        if (model is null)
        {
            return NotFound(new { paid = false });
        }

        return Json(new
        {
            paid = model.IsPaid,
            paidAt = model.PaidAt?.ToString("HH:mm dd/MM/yyyy"),
            completeUrl = model.IsPaid
                ? Url.Action(nameof(CheckoutComplete), new { sessionId = model.SessionId })
                : null
        });
    }

    [HttpGet]
    public IActionResult CheckoutComplete(int sessionId)
    {
        var bill = _customerOrderService.GetBill(sessionId);

        if (bill is null || !bill.IsPaid)
        {
            return View("InvalidQr");
        }

        return View(bill);
    }

    private void RenewCustomerPhoneCookie(string phone)
    {
        Response.Cookies.Append("customer_phone", phone, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(30),
            HttpOnly = true,
            IsEssential = true
        });
    }
}

public class CustomerIdentifyRequest
{
    public string QrToken { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
