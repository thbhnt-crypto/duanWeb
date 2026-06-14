using System.Security.Claims;
using DuAnWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuAnWeb.Controllers;

[Authorize(Policy = "KitchenOnly")]
public class KitchenController(IKdsService kdsService) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return RedirectToAction(nameof(Orders));
    }

    [HttpGet]
    public async Task<IActionResult> Orders(CancellationToken cancellationToken)
    {
        var model = await kdsService.GetActiveOrdersAsync(cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkItemDone(long orderItemId, CancellationToken cancellationToken)
    {
        try
        {
            var userId = long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : (long?)null;
            await kdsService.MarkItemDoneAsync(orderItemId, userId, cancellationToken);
            TempData["Success"] = "Đã cập nhật món sang DONE.";
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Orders));
    }
}
