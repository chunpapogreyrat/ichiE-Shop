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
        await _signIn.SignInAsync(data);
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
        await _signIn.SignInAsync(data);
        if (IsAjax()) return Json(new { success = true, redirectUrl = "/" });
        return Redirect("/");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/");
    }
}
