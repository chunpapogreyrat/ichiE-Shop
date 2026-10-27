using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.UserDirectory;

/// <summary>
/// Kiểm lại phiên ở MỖI request có token (Sprint C3 — vá R6, R13). Chữ ký JWT hợp lệ (khóa công khai của Identity
/// service) chưa đủ: tài khoản không được bị khóa, và dấu bảo mật trong token không được cũ hơn dấu Core đang biết.
/// Từ microservice G2, service (Core, Inventory…) kiểm trên BẢN SAO tài khoản của mình (UserDirectory, cập nhật bằng sự kiện từ Identity) thay vì bảng
/// tài khoản gốc — xem <see cref="IUserDirectoryService.ValidateSessionAsync"/>. MVC nhận 401 thì ExpiredSessionFilter
/// tự đăng xuất và đưa về trang đăng nhập.
/// </summary>
public static class SessionValidator
{
    public const string StampClaim = "sstamp";

    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var stamp = principal.FindFirstValue(StampClaim);
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(stamp))
        {
            context.Fail("Token thiếu định danh người dùng.");
            return;
        }

        var issuedAt = long.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Iat), out var iat)
            ? DateTimeOffset.FromUnixTimeSeconds(iat).UtcDateTime
            : DateTime.MinValue;   // token không có iat → coi như rất cũ (chỉ hợp lệ khi dấu khớp)

        var identity = new SessionIdentity(
            userId,
            principal.FindFirstValue(ClaimTypes.Name) ?? userId,
            principal.FindFirstValue(JwtRegisteredClaimNames.Email) ?? principal.FindFirstValue(ClaimTypes.Email),
            principal.FindFirstValue("fullName"),
            principal.FindAll(ClaimTypes.Role).Select(c => c.Value).FirstOrDefault() ?? "Customer",
            stamp,
            issuedAt);

        var directory = context.HttpContext.RequestServices.GetRequiredService<IUserDirectoryService>();
        var reason = await directory.ValidateSessionAsync(identity);
        if (reason is not null)
            context.Fail(reason);
    }
}
