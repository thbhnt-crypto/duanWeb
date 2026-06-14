using System.Security.Claims;
using DuAnWeb.Models.Dtos;
using DuAnWeb.Models.ViewModels.Account;
using DuAnWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuAnWeb.Controllers;

public class AccountController(IAuthService authService) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null, string area = "ADMIN")
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectByArea(User.FindFirstValue("activeArea") ?? User.FindFirstValue(ClaimTypes.Role));
        }

        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl,
            Area = NormalizeArea(ResolveArea(area, returnUrl))
        });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        model.Area = NormalizeArea(model.Area);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await authService.ValidateCredentialsAsync(new LoginRequest
        {
            Username = model.Username,
            Password = model.Password,
            Area = model.Area
        });

        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Sai tài khoản, mật khẩu hoặc tài khoản không có quyền vào khu vực này.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("fullName", user.FullName),
            new("activeArea", user.ActiveArea)
        };

        foreach (var permission in user.Permissions)
        {
            claims.Add(new Claim(ClaimTypes.Role, permission));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
        {
            IsPersistent = false,
            AllowRefresh = true
        });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectByArea(user.ActiveArea);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectByArea(string? area)
    {
        return NormalizeArea(area) switch
        {
            "CASHIER" => RedirectToAction("Tables", "Cashier"),
            "KITCHEN" => RedirectToAction("Orders", "Kitchen"),
            _ => RedirectToAction("Dashboard", "Admin")
        };
    }

    private static string ResolveArea(string? area, string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl))
        {
            if (returnUrl.StartsWith("/Kitchen", StringComparison.OrdinalIgnoreCase))
            {
                return "KITCHEN";
            }

            if (returnUrl.StartsWith("/Cashier", StringComparison.OrdinalIgnoreCase))
            {
                return "CASHIER";
            }
        }

        return area ?? "ADMIN";
    }

    private static string NormalizeArea(string? area)
        => area?.Trim().ToUpperInvariant() switch
        {
            "CASHIER" => "CASHIER",
            "KITCHEN" => "KITCHEN",
            _ => "ADMIN"
        };
}
