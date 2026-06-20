using System.Net;
using System.Net.NetworkInformation;
using System.Security.Claims;
using ClosedXML.Excel;
using DuAnWeb.Models.Dtos;
using DuAnWeb.Models.ViewModels.Admin;
using DuAnWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuAnWeb.Controllers;

[Authorize(Policy = "AdminOnly")]
[AutoValidateAntiforgeryToken]
public class AdminController(
    IAdminService adminService,
    IQrService qrService,
    IWebHostEnvironment environment,
    IConfiguration configuration) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Dashboard()
        => View(await adminService.GetDashboardAsync());

    [HttpGet]
    public async Task<IActionResult> Menu()
        => View(new AdminMenuViewModel
        {
            Categories = await adminService.GetCategoriesAsync(includeInactive: false),
            MenuItems = await adminService.GetMenuItemsAsync(includeInactive: false)
        });

    [HttpPost]
    public async Task<IActionResult> CreateCategory(CreateCategoryRequest request)
        => await RunAndReturnAsync(() => adminService.CreateCategoryAsync(request), "Đã thêm danh mục.");

    [HttpPost]
    public async Task<IActionResult> UpdateCategory(int id, UpdateCategoryRequest request)
        => await RunAndReturnAsync(() => adminService.UpdateCategoryAsync(id, request), "Đã cập nhật danh mục.");

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id)
        => await RunAndReturnAsync(() => adminService.DeleteCategoryAsync(id), "Đã xóa danh mục.");

    [HttpPost]
    public async Task<IActionResult> CreateMenuItem(CreateMenuItemRequest request, IFormFile? imageFile)
    {
        return await RunAndReturnAsync(async () =>
        {
            request.ImageUrl = await SaveImageAsync(imageFile, request.ImageUrl);
            await adminService.CreateMenuItemAsync(request);
        }, "Đã thêm món ăn.");
    }

    [HttpPost]
    public async Task<IActionResult> UpdateMenuItem(long id, UpdateMenuItemRequest request, IFormFile? imageFile)
    {
        return await RunAndReturnAsync(async () =>
        {
            request.ImageUrl = await SaveImageAsync(imageFile, request.ImageUrl);
            await adminService.UpdateMenuItemAsync(id, request);
        }, "Đã cập nhật món ăn.");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteMenuItem(long id)
        => await RunAndReturnAsync(() => adminService.DeleteMenuItemAsync(id), "Đã xóa món ăn.");

    [HttpPost]
    public async Task<IActionResult> SetAvailability(long id, bool isAvailable)
    {
        long? userId = long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : null;
        return await RunAndReturnAsync(
            () => adminService.SetMenuItemAvailabilityAsync(id, isAvailable, userId),
            isAvailable ? "Món đã mở bán." : "Món đã tạm ngừng bán.");
    }

    [HttpGet]
    public async Task<IActionResult> Tables()
    {
        var baseUrl = GetQrBaseUrl();
        ViewData["QrBaseUrl"] = baseUrl;
        return View(await adminService.GetTablesAsync(baseUrl));
    }

    [HttpGet]
    public async Task<IActionResult> TableQr(int id)
    {
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate, max-age=0";
        Response.Headers.Pragma = "no-cache";
        Response.Headers.Expires = "0";

        var baseUrl = GetQrBaseUrl();
        var table = await adminService.GetTableAsync(id, baseUrl);
        return table == null
            ? NotFound()
            : File(qrService.GeneratePng(table.QrUrl), "image/png");
    }

    [HttpGet]
    public async Task<IActionResult> Inventory()
        => View(await adminService.GetTodayStocksAsync());

    [HttpPost]
    public async Task<IActionResult> UpdateStock(long itemId, UpdateDailyStockRequest request)
        => await RunAndReturnAsync(
            () => adminService.UpdateTodayStockAsync(itemId, request),
            "Đã cập nhật kho hôm nay.",
            nameof(Inventory));

    [HttpGet]
    public async Task<IActionResult> Feedbacks()
        => View(await adminService.GetFeedbacksAsync());

    [HttpGet]
    public async Task<IActionResult> PaidBills(DateTime? fromDate, DateTime? toDate, string? search)
    {
        var from = (fromDate ?? DateTime.Today.AddDays(-30)).Date;
        var to = (toDate ?? DateTime.Today).Date;
        if (from > to)
        {
            (from, to) = (to, from);
        }

        ViewData["FromDate"] = from.ToString("yyyy-MM-dd");
        ViewData["ToDate"] = to.ToString("yyyy-MM-dd");
        ViewData["Search"] = search?.Trim() ?? string.Empty;
        return View(await adminService.GetPaidBillsAsync(from, to, search));
    }

    [HttpGet]
    public async Task<IActionResult> ExportRevenue(DateTime? fromDate, DateTime? toDate)
    {
        var lines = await adminService.GetRevenueReportAsync(fromDate, toDate);
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Doanh thu");
        var headers = new[]
        {
            "Mã bill",
            "Bàn",
            "Thời gian thanh toán",
            "Phương thức",
            "Món",
            "Số lượng",
            "Đơn giá",
            "Tiền món",
            "Tạm tính bill",
            "Phí dịch vụ",
            "Thuế",
            "Tổng bill"
        };

        for (var index = 0; index < headers.Length; index++)
        {
            sheet.Cell(1, index + 1).Value = headers[index];
            sheet.Cell(1, index + 1).Style.Font.Bold = true;
        }

        var row = 2;
        foreach (var line in lines)
        {
            sheet.Cell(row, 1).Value = line.BillCode;
            sheet.Cell(row, 2).Value = line.TableName;
            sheet.Cell(row, 3).Value = line.PaidAt;
            sheet.Cell(row, 4).Value = line.PaymentMethod;
            sheet.Cell(row, 5).Value = line.ItemName;
            sheet.Cell(row, 6).Value = line.Quantity;
            sheet.Cell(row, 7).Value = line.UnitPrice;
            sheet.Cell(row, 8).Value = line.LineTotal;
            sheet.Cell(row, 9).Value = line.SubtotalAmount;
            sheet.Cell(row, 10).Value = line.ServiceFeeAmount;
            sheet.Cell(row, 11).Value = line.TaxAmount;
            sheet.Cell(row, 12).Value = line.FinalAmount;
            row++;
        }

        sheet.Columns().AdjustToContents();
        sheet.RangeUsed()?.SetAutoFilter();
        sheet.Column(3).Style.DateFormat.Format = "HH:mm dd/MM/yyyy";
        sheet.Columns(7, 12).Style.NumberFormat.Format = "#,##0";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var fileName = $"bao-cao-doanh-thu-{DateTime.Now:yyyyMMddHHmm}.xlsx";
        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    private string GetQrBaseUrl()
    {
        var configuredUrl = configuration["Qr:PublicBaseUrl"]?.Trim();
        if (!string.IsNullOrWhiteSpace(configuredUrl)
            && !configuredUrl.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return configuredUrl.TrimEnd('/');
        }

        var port = configuration.GetValue<int?>("Qr:PublicPort") is { } configuredPort and > 0
            ? configuredPort
            : Request.Host.Port ?? 5026;
        var requestHost = Request.Host.Host;
        if (IPAddress.TryParse(requestHost, out var requestIp)
            && IsPrivateIpv4Address(requestIp.ToString()))
        {
            return $"http://{requestIp}:{port}";
        }

        var lanIp = GetLanIpv4Address();

        if (!string.IsNullOrWhiteSpace(lanIp))
        {
            return $"http://{lanIp}:{port}";
        }

        var fallbackHost = string.IsNullOrWhiteSpace(Request.Host.Host) || Request.Host.Host is "0.0.0.0" or "::"
            ? "localhost"
            : Request.Host.Host;
        return $"http://{fallbackHost}:{port}";
    }

    private static string? GetLanIpv4Address()
    {
        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(networkInterface =>
                    networkInterface.OperationalStatus == OperationalStatus.Up
                    && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback
                    && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                .Select(networkInterface => new
                {
                    NetworkInterface = networkInterface,
                    Properties = networkInterface.GetIPProperties()
                })
                .Where(item => item.Properties.GatewayAddresses.Any(gateway =>
                    gateway.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
                    && !gateway.Address.Equals(IPAddress.Any)))
                .OrderBy(item => item.NetworkInterface.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 0 : 1)
                .ThenByDescending(item => item.NetworkInterface.Speed)
                .ToList();

            var addresses = interfaces
                .SelectMany(item => item.Properties.UnicastAddresses)
                .Select(unicastAddress => unicastAddress.Address)
                .Where(address => address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                .Where(address => !IPAddress.IsLoopback(address))
                .Select(address => address.ToString())
                .Where(IsPrivateIpv4Address)
                .Distinct()
                .ToList();

            return addresses.FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    private static bool IsPrivateIpv4Address(string address)
    {
        if (!IPAddress.TryParse(address, out var ipAddress))
        {
            return false;
        }

        var bytes = ipAddress.GetAddressBytes();
        return bytes[0] == 10
            || bytes[0] == 192 && bytes[1] == 168
            || bytes[0] == 172 && bytes[1] is >= 16 and <= 31;
    }

    private async Task<IActionResult> RunAndReturnAsync(Func<Task> action, string successMessage, string redirectAction = nameof(Menu))
    {
        try
        {
            await action();
            TempData["Success"] = successMessage;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(redirectAction);
    }

    private async Task<string?> SaveImageAsync(IFormFile? file, string? currentUrl)
    {
        if (file == null || file.Length == 0)
        {
            return string.IsNullOrWhiteSpace(currentUrl) ? null : currentUrl.Trim();
        }

        if (file.Length > 5 * 1024 * 1024)
        {
            throw new ArgumentException("Ảnh không được vượt quá 5 MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
        {
            throw new ArgumentException("Chỉ hỗ trợ ảnh JPG, PNG hoặc WEBP.");
        }

        var folder = Path.Combine(environment.WebRootPath, "uploads", "menu-items");
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        await using var stream = System.IO.File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(stream);
        return $"/uploads/menu-items/{fileName}";
    }
}
