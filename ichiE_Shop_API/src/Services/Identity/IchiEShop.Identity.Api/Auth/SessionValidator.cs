using System.Security.Claims;
using IchiEShop.Identity.Domain;
using IchiEShop.Identity.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;

namespace IchiEShop.Identity.Api.Auth;

/// <summary>
/// Kiểm lại phiên ở MỖI request có token gửi tới Identity (Sprint C3 — vá R6, R13): chữ ký hợp lệ chưa đủ, tài khoản phải
/// còn tồn tại, không bị khóa, và dấu bảo mật trong token phải khớp CSDL. Identity là nơi giữ dữ liệu gốc nên kiểm thẳng
/// CSDL của mình; các service khác kiểm trên bản sao cập nhật bằng sự kiện (xem SessionValidator của Core).
/// </summary>
public static class SessionValidator
{
    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            context.Fail("Token thiếu định danh người dùng.");
            return;
        }

        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            context.Fail("Tài khoản không còn tồn tại.");
            return;
        }
        if (user.Status == AccountStatuses.Locked)
        {
            context.Fail("Tài khoản đã bị khóa.");
            return;
        }
        var stamp = context.Principal!.FindFirstValue(JwtTokenService.StampClaim);
        if (string.IsNullOrEmpty(stamp) || !string.Equals(stamp, user.SecurityStamp, StringComparison.Ordinal))
            context.Fail("Phiên đăng nhập không còn hiệu lực (mật khẩu đã thay đổi).");
    }
}
