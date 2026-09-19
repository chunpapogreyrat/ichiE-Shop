using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class AuthController : Controller
{
    private readonly ApiClient _api;
    public AuthController(ApiClient api) => _api = api;

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginVm vm, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(vm);
        var (ok, data, error) = await _api.PostAsync<AuthResponseDto>(
            "api/auth/login", new { userName = vm.UserName, password = vm.Password });
        if (!ok || data?.Token is null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Đăng nhập thất bại.");
            return View(vm);
        }
        await SignInAsync(data);
        return Redirect(string.IsNullOrEmpty(returnUrl) ? "/" : returnUrl);
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var (ok, data, error) = await _api.PostAsync<AuthResponseDto>(
            "api/auth/register",
            new { fullName = vm.FullName, userName = vm.UserName, email = vm.Email, password = vm.Password, phone = vm.Phone });
        if (!ok || data?.Token is null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Đăng ký thất bại.");
            return View(vm);
        }
        await SignInAsync(data);
        return Redirect("/");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/");
    }

    private static string? ExtractUserId(string? token)
    {
        if (string.IsNullOrEmpty(token)) return null;
        var parts = token.Split('.');
        if (parts.Length < 2) return null;
        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        switch (payload.Length % 4) { case 2: payload += "=="; break; case 3: payload += "="; break; }
        try
        {
            var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(payload));
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier", out var p))
                return p.GetString();
            if (doc.RootElement.TryGetProperty("sub", out p))
                return p.GetString();
        }
        catch { }
        return null;
    }

    private async Task SignInAsync(AuthResponseDto data)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, data.UserName),
            new("access_token", data.Token!),
            new("fullName", data.FullName ?? string.Empty)
        };
        var userId = ExtractUserId(data.Token);
        if (!string.IsNullOrEmpty(userId))
        {
            claims.Add(new(ClaimTypes.NameIdentifier, userId));
        }
        claims.AddRange((data.Roles ?? Array.Empty<string>()).Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(2) });
    }
}
