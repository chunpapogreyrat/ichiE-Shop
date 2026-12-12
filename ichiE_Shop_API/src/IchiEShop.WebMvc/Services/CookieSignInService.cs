using System.Security.Claims;
using IchiEShop.Application.DTOs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace IchiEShop.WebMvc.Services;

/// <summary>Đăng nhập cookie từ kết quả API — dùng chung cho form đăng nhập khách và form đăng nhập admin.</summary>
public class CookieSignInService
{
    private readonly IHttpContextAccessor _http;
    public CookieSignInService(IHttpContextAccessor http) => _http = http;

    /// <param name="persistent">true = "Ghi nhớ tôi" (cookie còn sau khi đóng trình duyệt); false = cookie phiên;
    /// null = giữ như phiên hiện tại (dùng khi nạp lại token sau đổi mật khẩu).</param>
    public async Task SignInAsync(AuthResponseDto data, bool? persistent = null)
    {
        if (persistent is null)
        {
            var current = await _http.HttpContext!.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            persistent = current.Properties?.IsPersistent ?? true;
        }
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, data.UserName),
            new("access_token", data.Token!),
            new("fullName", data.FullName ?? string.Empty)
        };
        if (!string.IsNullOrEmpty(data.Avatar)) claims.Add(new(AvatarClaim, data.Avatar));
        var userId = ExtractUserId(data.Token);
        if (!string.IsNullOrEmpty(userId))
            claims.Add(new(ClaimTypes.NameIdentifier, userId));
        claims.AddRange((data.Roles ?? Array.Empty<string>()).Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await _http.HttpContext!.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            // Cookie hết hạn CÙNG LÚC với JWT (không gia hạn trượt) → phiên MVC không thể sống lâu hơn token API.
            new AuthenticationProperties { IsPersistent = persistent.Value, ExpiresUtc = ExpiryOf(data) });
    }

    public const string AvatarClaim = "avatar";

    /// <summary>Cập nhật ảnh đại diện ghi trong cookie (menu trái đọc từ đây, khỏi gọi API ở mọi trang). Giữ nguyên hạn phiên.</summary>
    public async Task SyncAvatarAsync(string? avatar)
    {
        var ctx = _http.HttpContext!;
        var value = string.IsNullOrEmpty(avatar) ? null : avatar;
        if (ctx.User.FindFirst(AvatarClaim)?.Value == value) return;

        var current = await ctx.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (!current.Succeeded) return;
        var claims = current.Principal.Claims.Where(c => c.Type != AvatarClaim).ToList();
        if (value is not null) claims.Add(new Claim(AvatarClaim, value));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, current.Properties);
        ctx.User = principal;   // trang đang dựng cũng hiện đúng ảnh
    }

    private static DateTimeOffset ExpiryOf(AuthResponseDto data) =>
        data.ExpiresAt is { } exp
            ? new DateTimeOffset(DateTime.SpecifyKind(exp, DateTimeKind.Utc))
            : DateTimeOffset.UtcNow.AddHours(2);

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
}
