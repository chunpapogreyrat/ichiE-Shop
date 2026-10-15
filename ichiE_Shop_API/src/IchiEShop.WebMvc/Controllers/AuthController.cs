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
    private readonly CookieSignInService _signIn;
    public AuthController(ApiClient api, CookieSignInService signIn)
    {
        _api = api;
        _signIn = signIn;
    }

    private bool IsAjax() =>
        string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

    private string? FirstModelError() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();

    [HttpGet]
    public IActionResult Login(string? returnUrl = null, string? expired = null)
    {
        if (expired is "1" || string.Equals(expired, "true", StringComparison.OrdinalIgnoreCase)) TempData["AuthError"] = "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.";
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.Auth)]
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
        await _signIn.SignInAsync(data, vm.RememberMe);
        // Chỉ quay về đường dẫn NỘI BỘ: returnUrl lấy từ query string nên kẻ xấu có thể gài "https://trang-gia.com"
        // (open redirect) hoặc "javascript:..." (JS gán thẳng vào location.href → chạy mã). Url.IsLocalUrl chặn cả hai.
        var redirectUrl = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/";
        if (IsAjax()) return Json(new { success = true, redirectUrl });
        return LocalRedirect(redirectUrl);
    }

    // auth.html gộp double-slider 1 trang (Mục 9.3) — /Auth/Register chỉ còn là URL tương thích ngược,
    // đưa thẳng về Auth/Login với tab Đăng ký đang mở (main.js đọc location.hash).
    [HttpGet]
    public IActionResult Register() => Redirect("/Auth/Login#register");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.Auth)]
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
        await _signIn.SignInAsync(data, persistent: true);
        if (IsAjax()) return Json(new { success = true, redirectUrl = "/" });
        return Redirect("/");
    }

    // Quên mật khẩu: luôn trả cùng một thông báo dù email có tồn tại hay không (API cũng không tiết lộ) — chống dò tài khoản.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.Auth)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordVm vm)
    {
        if (!ModelState.IsValid)
            return Json(new { success = false, message = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin." });

        var (ok, _, error) = await _api.PostAsync<object>("api/auth/forgot-password", new { email = vm.Email });
        if (!ok) return Json(new { success = false, message = error ?? "Chưa gửi được yêu cầu, vui lòng thử lại sau." });
        return Json(new { success = true, message = "Nếu email này đã đăng ký, ichiE vừa gửi liên kết đặt lại mật khẩu (có hiệu lực 1 giờ). Bạn kiểm tra hộp thư giúp ichiE nhé." });
    }

    // Liên kết trong email trỏ về đây. Trang dùng lại khung auth-card ở ô "Quên mật khẩu" (không thêm giao diện mới).
    [HttpGet]
    public IActionResult ResetPassword(string? email = null, string? token = null)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            return Redirect("/Auth/Login#forgot");
        ViewData["ResetEmail"] = email;
        ViewData["ResetToken"] = token;
        return View("Login");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.Auth)]
    public async Task<IActionResult> ResetPassword(ResetPasswordVm vm)
    {
        if (!ModelState.IsValid)
            return Json(new { success = false, message = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin." });

        var (ok, _, error) = await _api.PostAsync<object>("api/auth/reset-password", new
        {
            email = vm.Email,
            token = vm.Token,
            newPassword = vm.NewPassword
        });
        if (!ok) return Json(new { success = false, message = error ?? "Đặt lại mật khẩu thất bại." });
        return Json(new { success = true, redirectUrl = "/Auth/Login#login" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/");
    }
}
