using System.Net;
using System.Net.NetworkInformation;
using System.Security.Claims;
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
        return View(await adminService.GetTablesAsync(baseUrl));
    }

    [HttpGet]
    public async Task<IActionResult> TableQr(int id)
    {
        var baseUrl = GetQrBaseUrl();
        var table = await adminService.GetTableAsync(id, baseUrl);
        return table == null
            ? NotFound()
            : File(qrService.GeneratePng(table.QrUrl), "image/png");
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
            var addresses = NetworkInterface.GetAllNetworkInterfaces()
                .Where(networkInterface =>
                    networkInterface.OperationalStatus == OperationalStatus.Up
                    && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(networkInterface => networkInterface.GetIPProperties().UnicastAddresses)
                .Select(unicastAddress => unicastAddress.Address)
                .Where(address => address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                .Where(address => !IPAddress.IsLoopback(address))
                .Select(address => address.ToString())
                .Where(IsPrivateIpv4Address)
                .Distinct()
                .ToList();

            return addresses.FirstOrDefault(address => address.StartsWith("192.168.", StringComparison.Ordinal))
                ?? addresses.FirstOrDefault(address => address.StartsWith("10.", StringComparison.Ordinal))
                ?? addresses.FirstOrDefault();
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

    private async Task<IActionResult> RunAndReturnAsync(Func<Task> action, string successMessage)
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

        return RedirectToAction(nameof(Menu));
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
