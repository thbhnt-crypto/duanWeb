using DuAnWeb.Models.ViewModels.Customer;
using Microsoft.AspNetCore.Mvc;

namespace DuAnWeb.Controllers;

public class CustomerController : Controller
{
    private static readonly IReadOnlyDictionary<string, CustomerTableSeed> TablesByQrToken =
        new Dictionary<string, CustomerTableSeed>(StringComparer.OrdinalIgnoreCase)
        {
            ["ban-01"] = new(1, "Ban 01"),
            ["table-01"] = new(1, "Ban 01")
        };

    private static readonly List<MenuItemCardViewModel> MenuItems =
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
        }
    ];

    [HttpGet]
    public IActionResult Index(string? qrToken)
    {
        if (string.IsNullOrWhiteSpace(qrToken) ||
            !TablesByQrToken.TryGetValue(qrToken.Trim(), out var table))
        {
            return View("InvalidQr");
        }

        var model = new CustomerHomeViewModel
        {
            TableId = table.Id,
            TableName = table.Name,
            QrToken = qrToken.Trim(),
            MenuItems = MenuItems
        };

        return View(model);
    }

    private sealed record CustomerTableSeed(int Id, string Name);
}
