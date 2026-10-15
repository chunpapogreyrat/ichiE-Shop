using System.Security.Claims;
using IchiEShop.Entity.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;

namespace IchiEShop.WebApi.Auth;

/// <summary>
/// Kiểm lại phiên ở MỖI request có token (Sprint C3 — vá R6, R13). Chữ ký JWT hợp lệ chưa đủ: tài khoản phải còn tồn tại,
/// không bị khóa, và "security stamp" trong token phải khớp DB. Identity tự đổi stamp khi đặt lại/đổi mật khẩu → mọi token
/// cũ hết hiệu lực ngay; admin khóa tài khoản → token đang dùng bị từ chối ngay (trước đây còn sống tới khi hết hạn 120').
/// MVC nhận 401 thì ExpiredSessionFilter tự đăng xuất và đưa về trang đăng nhập.
/// </summary>
public static class SessionValidator
{
    public const string StampClaim = "sstamp";

    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            context.Fail("Token thiếu định danh người dùng.");
            return;
        }

        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            context.Fail("Tài khoản không còn tồn tại.");
            return;
        }
        if (user.Status == "Locked")
        {
            context.Fail("Tài khoản đã bị khóa.");
            return;
        }
        var stamp = context.Principal!.FindFirstValue(StampClaim);
        if (string.IsNullOrEmpty(stamp) || !string.Equals(stamp, user.SecurityStamp, StringComparison.Ordinal))
            context.Fail("Phiên đăng nhập không còn hiệu lực (mật khẩu đã thay đổi).");
    }
}
