using IchiEShop.Application.Common;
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
    private readonly IConfiguration _config;
    public AuthController(ApiClient api, CookieSignInService signIn, IConfiguration config)
    {
        _api = api;
        _signIn = signIn;
        _config = config;
    }

    /// <summary>OAuth Client ID của nút Google (mã công khai). Trống = ẩn nút.</summary>
    private string? GoogleClientId => _config["Google:ClientId"] is { Length: > 0 } id ? id.Trim() : null;

    /// <summary>App ID của nút Facebook (mã công khai). Trống = ẩn nút.</summary>
    private string? FacebookAppId => _config["Facebook:AppId"] is { Length: > 0 } id ? id.Trim() : null;

    private bool IsAjax() =>
        string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

    private string? FirstModelError() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null, string? expired = null)
    {
        if (expired is "1" || string.Equals(expired, "true", StringComparison.OrdinalIgnoreCase)) TempData["AuthError"] = "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.";
        ViewData["ReturnUrl"] = returnUrl;
        ViewData["ProductCount"] = (await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=1"))?.TotalItems ?? 0;
        ViewData["GoogleClientId"] = GoogleClientId;
        ViewData["FacebookAppId"] = FacebookAppId;
        ViewData["FacebookGraphVersion"] = _config["Facebook:GraphApiVersion"] is { Length: > 0 } v ? v.Trim() : "v26.0";
        return View();
    }

    /// <summary>
    /// Nút "Đăng nhập / Đăng ký bằng Google": trình duyệt nhận ID token (credential) từ Google rồi gửi về đây; Identity
    /// kiểm token và đăng nhập / tạo tài khoản. Email đã có tài khoản mật khẩu → trả <c>linkRequired</c>, trang hỏi mật khẩu
    /// rồi gửi lại kèm <paramref name="password"/> để liên kết (chỉ một lần).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.Auth)]
    public async Task<IActionResult> Google(string? credential, string? password, string? returnUrl = null)
    {
        if (GoogleClientId is null)
            return Json(new { success = false, message = "Đăng nhập bằng Google chưa được bật." });
        if (string.IsNullOrWhiteSpace(credential) || credential.Length > 4096)
            return Json(new { success = false, message = "Chưa nhận được thông tin từ Google, bạn bấm lại nút Google nhé." });

        return await ExternalAsync("Google", "api/auth/google", new
        {
            idToken = credential,
            password = string.IsNullOrEmpty(password) ? null : password
        }, returnUrl);
    }

    /// <summary>
    /// Nút "Tiếp tục với Facebook": Facebook JavaScript SDK trả access token cho trình duyệt rồi gửi về đây; Identity hỏi
    /// Facebook (token có thuộc đúng ứng dụng của shop không, tên, email) và đăng nhập / tạo tài khoản như Google. Thêm
    /// trường hợp Facebook không trả email → <c>emailRequired</c>: trang hỏi <paramref name="email"/> (Identity gửi mã 6 số →
    /// <c>codeSent</c>) rồi gửi lại kèm <paramref name="code"/>.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.Auth)]
    public async Task<IActionResult> Facebook(string? accessToken, string? password, string? email = null, string? code = null,
        string? returnUrl = null)
    {
        if (FacebookAppId is null)
            return Json(new { success = false, message = "Đăng nhập bằng Facebook chưa được bật." });
        if (string.IsNullOrWhiteSpace(accessToken) || accessToken.Length > 4096)
            return Json(new { success = false, message = "Chưa nhận được thông tin từ Facebook, bạn bấm lại nút Facebook nhé." });

        return await ExternalAsync("Facebook", "api/auth/facebook", new
        {
            accessToken,
            password = string.IsNullOrEmpty(password) ? null : password,
            email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            code = string.IsNullOrWhiteSpace(code) ? null : code.Trim()
        }, returnUrl);
    }

    /// <summary>Gọi Identity rồi đăng nhập cookie — dùng chung cho Google và Facebook.</summary>
    private async Task<IActionResult> ExternalAsync(string provider, string apiPath, object body, string? returnUrl)
    {
        var (ok, data, error) = await _api.PostAsync<ExternalLoginResultDto>(apiPath, body);
        if (!ok || data is null)
            return Json(new { success = false, message = error ?? $"Đăng nhập bằng {provider} thất bại." });
        if (data.Status == ExternalLoginResultDto.LinkRequired)
            return Json(new { success = false, linkRequired = true, email = data.Email });
        if (data.Status == ExternalLoginResultDto.EmailRequired)
            return Json(new { success = false, emailRequired = true });
        if (data.Status == ExternalLoginResultDto.CodeSent)
            return Json(new { success = false, codeSent = true, email = data.Email });
        if (data.Auth?.Token is null)
            return Json(new { success = false, message = $"Đăng nhập bằng {provider} thất bại." });

        await _signIn.SignInAsync(data.Auth, persistent: true);
        var redirectUrl = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/";
        return Json(new { success = true, created = data.Status == ExternalLoginResultDto.Created, redirectUrl });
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
        return Json(new { success = true, message = "Nếu email này đã đăng ký, ichiE vừa gửi mã xác nhận 6 số (hiệu lực 10 phút). Nhập mã cùng mật khẩu mới bên dưới nhé." });
    }

    // Trước đây email chứa liên kết đặt lại; nay dùng mã OTP nhập ngay ở ô "Quên mật khẩu" — liên kết cũ đưa về đó.
    [HttpGet]
    public IActionResult ResetPassword() => Redirect("/Auth/Login#forgot");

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
            code = vm.Code.Trim(),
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
