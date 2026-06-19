using System.Security.Claims;
using DuAnWeb.Exceptions;
using DuAnWeb.Models.ViewModels.Cashier;
using DuAnWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuAnWeb.Controllers;

[Authorize(Policy = "CashierOnly")]
public class CashierController(ICashierService cashierService, IPaymentService paymentService) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return RedirectToAction(nameof(Tables));
    }

    [HttpGet]
    public async Task<IActionResult> Tables(CancellationToken cancellationToken)
    {
        var model = await cashierService.GetTablesAsync(cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Bill(long sessionId, CancellationToken cancellationToken)
    {
        var model = await cashierService.GetBillBySessionAsync(sessionId, cancellationToken);

        if (model == null)
        {
            TempData["Error"] = "Không tìm thấy bill/session đang phục vụ.";
            return RedirectToAction(nameof(Tables));
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> BillByTable(int id, CancellationToken cancellationToken)
    {
        var model = await cashierService.GetBillByTableAsync(id, cancellationToken);

        if (model == null)
        {
            TempData["Error"] = "Bàn này chưa có session đang phục vụ.";
            return RedirectToAction(nameof(Tables));
        }

        return RedirectToAction(nameof(Bill), new { sessionId = model.SessionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(PaymentConfirmViewModel request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Dữ liệu thanh toán không hợp lệ.";
            return RedirectToAction(nameof(Bill), new { sessionId = request.SessionId });
        }

        try
        {
            var cashierUserId = long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : 0;
            var result = await paymentService.ConfirmCashPaymentAsync(request, cashierUserId, cancellationToken);
            return RedirectToAction(nameof(PaymentSuccess), new { billId = result.BillId });
        }
        catch (Exception ex) when (ex is PaymentBlockedException or KeyNotFoundException or InvalidOperationException)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Bill), new { sessionId = request.SessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForceCloseSession(long sessionId, CancellationToken cancellationToken)
    {
        try
        {
            await cashierService.ForceCloseSessionAsync(sessionId, cancellationToken);
            TempData["Success"] = "Đã đóng phiên hoạt động của bàn thành công.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Không thể đóng phiên hoạt động: " + ex.Message;
        }

        return RedirectToAction(nameof(Tables));
    }

    [HttpGet]
    public async Task<IActionResult> PaymentSuccess(long billId, CancellationToken cancellationToken)
    {
        var model = await paymentService.GetPaymentSuccessAsync(billId, cancellationToken);

        if (model == null)
        {
            TempData["Error"] = "Không tìm thấy bill đã thanh toán.";
            return RedirectToAction(nameof(Tables));
        }

        return View(model);
    }
}
