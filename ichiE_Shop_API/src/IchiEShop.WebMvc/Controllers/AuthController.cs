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

    private bool IsAjax() =>
        string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

    private string? FirstModelError() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm vm, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            if (IsAjax()) return Json(new { success = false, message = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin." });
            TempData["AuthError"] = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin.";
            return Redirect("/Auth/Login");
        }
        var (ok, data, error) = await _api.PostAsync<AuthResponseDto>(
            "api/auth/login", new { userName = vm.UserName, password = vm.Password });
        if (!ok || data?.Token is null)
        {
            if (IsAjax()) return Json(new { success = false, message = error ?? "Đăng nhập thất bại." });
            TempData["AuthError"] = error ?? "Đăng nhập thất bại.";
            return Redirect("/Auth/Login");
        }
        await SignInAsync(data);
        var redirectUrl = string.IsNullOrEmpty(returnUrl) ? "/" : returnUrl;
        if (IsAjax()) return Json(new { success = true, redirectUrl });
        return Redirect(redirectUrl);
    }

    // auth.html gộp double-slider 1 trang (Mục 9.3) — /Auth/Register chỉ còn là URL tương thích ngược,
    // đưa thẳng về Auth/Login với tab Đăng ký đang mở (main.js đọc location.hash).
    [HttpGet]
    public IActionResult Register() => Redirect("/Auth/Login#register");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        if (!ModelState.IsValid)
        {
            if (IsAjax()) return Json(new { success = false, message = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin." });
            TempData["AuthError"] = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin.";
            return Redirect("/Auth/Login#register");
        }
        var userName = string.IsNullOrWhiteSpace(vm.UserName) ? vm.Email : vm.UserName;
        var (ok, data, error) = await _api.PostAsync<AuthResponseDto>(
            "api/auth/register",
            new { fullName = vm.FullName, userName, email = vm.Email, password = vm.Password, phone = vm.Phone });
        if (!ok || data?.Token is null)
        {
            if (IsAjax()) return Json(new { success = false, message = error ?? "Đăng ký thất bại." });
            TempData["AuthError"] = error ?? "Đăng ký thất bại.";
            return Redirect("/Auth/Login#register");
        }
        await SignInAsync(data);
        if (IsAjax()) return Json(new { success = true, redirectUrl = "/" });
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
