using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Đăng nhập khu vực quản trị (/Admin/Login). Chỉ tài khoản Admin/Staff được vào.</summary>
[Area("Admin")]
[AllowAnonymous]
public class LoginController : Controller
{
    private static readonly string[] StaffRoles = { "Admin", "Staff" };

    private readonly ApiClient _api;
    private readonly CookieSignInService _signIn;

    public LoginController(ApiClient api, CookieSignInService signIn)
    {
        _api = api;
        _signIn = signIn;
    }

    [HttpGet("Admin/Login")]
    public IActionResult Index(string? returnUrl = null, string? denied = null, string? expired = null)
    {
        if (User.Identity?.IsAuthenticated == true && StaffRoles.Any(User.IsInRole))
            return LocalRedirect(SafeReturnUrl(returnUrl));

        ViewData["ReturnUrl"] = returnUrl;
        // Cờ đến từ query string (?denied=1 / ?expired=1) — model binding của bool không hiểu "1" nên nhận chuỗi.
        ViewData["Denied"] = IsFlag(denied);
        ViewData["Expired"] = IsFlag(expired);
        return View();
    }

    [HttpPost("Admin/Login")]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.Auth)]
    public async Task<IActionResult> Index(LoginVm vm, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            var msg = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();
            return Json(new { success = false, message = msg ?? "Vui lòng kiểm tra lại thông tin." });
        }

        var (ok, data, error) = await _api.PostAsync<AuthResponseDto>(
            "api/auth/login", new { userName = vm.UserName, password = vm.Password });
        if (!ok || data?.Token is null)
            return Json(new { success = false, message = error ?? "Đăng nhập thất bại." });

        // Khách hàng đăng nhập đúng mật khẩu nhưng không có quyền quản trị: không tạo phiên ở đây.
        if (!(data.Roles ?? Array.Empty<string>()).Any(r => StaffRoles.Contains(r)))
            return Json(new { success = false, message = "Tài khoản này không có quyền truy cập khu vực quản trị." });

        await _signIn.SignInAsync(data, persistent: true);
        return Json(new { success = true, redirectUrl = SafeReturnUrl(returnUrl) });
    }

    private static bool IsFlag(string? value) => value is "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    // Chỉ chấp nhận URL nội bộ thuộc khu vực /Admin (chống open-redirect).
    private string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
        && returnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)
        && !returnUrl.StartsWith("/Admin/Login", StringComparison.OrdinalIgnoreCase)
            ? returnUrl
            : "/Admin/Dashboard";
}
