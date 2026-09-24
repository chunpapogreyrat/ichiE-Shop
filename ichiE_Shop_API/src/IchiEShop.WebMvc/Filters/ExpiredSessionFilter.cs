using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace IchiEShop.WebMvc.Filters;

/// <summary>
/// Khi API trả 401 cho yêu cầu có token (token hết hạn, khóa ký đã đổi, tài khoản bị xóa…), phiên đăng nhập của MVC đã vô nghĩa:
/// đăng xuất cookie và đưa khách về trang đăng nhập. Trước đây <see cref="ApiClient"/> nuốt lỗi nên trang tài khoản/admin
/// hiện trống mà người dùng vẫn tưởng mình đang đăng nhập.
/// </summary>
public class ExpiredSessionFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (http.Items.ContainsKey(ApiClient.SessionExpiredKey) && http.User.Identity?.IsAuthenticated == true)
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            var isAjax = string.Equals(http.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
            var isAdmin = http.Request.Path.StartsWithSegments("/Admin");
            var login = isAdmin ? "/Admin/Login" : "/Auth/Login";
            var returnUrl = isAjax ? null : http.Request.Path + http.Request.QueryString;

            context.Result = isAjax
                ? new JsonResult(new { success = false, needLogin = true, message = "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại." })
                    { StatusCode = StatusCodes.Status401Unauthorized }
                : new RedirectResult(returnUrl is { Length: > 1 } && http.Request.Method == HttpMethods.Get
                    ? $"{login}?returnUrl={Uri.EscapeDataString(returnUrl)}&expired=1"
                    : $"{login}?expired=1");
        }
        await next();
    }
}
