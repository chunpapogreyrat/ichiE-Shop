using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace IchiEShop.WebMvc.Services;

/// <summary>
/// Giới hạn tần suất cho các form công khai (audit 2026-10-16, R30). Đặt ở MVC vì chỉ MVC thấy IP thật của khách —
/// MVC gọi API server-to-server nên API luôn thấy một IP. Đếm theo IP, cửa sổ cố định 1 phút.
/// Vượt ngưỡng → 429 kèm JSON { success:false, message } để script của các form hiện thông báo như lỗi thường.
/// </summary>
public static class RateLimits
{
    /// <summary>Gửi liên hệ / bài viết / ký gửi (có tải ảnh), tra đơn bằng mã + SĐT.</summary>
    public const string PublicForms = "public-forms";
    /// <summary>Đăng nhập, đăng ký, quên/đặt lại mật khẩu (khóa tài khoản của Identity vẫn chạy song song).</summary>
    public const string Auth = "auth";
    /// <summary>Hỏi trợ lý AI trong khung chat (hạn mức 10 câu / ngày do Core đếm, đây chỉ chặn bấm dồn dập).</summary>
    public const string Assistant = "assistant";

    public static IServiceCollection AddIchiERateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(PublicForms, ctx => PerIp(ctx, permitPerMinute: 8));
            o.AddPolicy(Auth, ctx => PerIp(ctx, permitPerMinute: 10));
            o.AddPolicy(Assistant, ctx => PerIp(ctx, permitPerMinute: 6));
            o.OnRejected = async (ctx, token) =>
            {
                ctx.HttpContext.Response.ContentType = "application/json; charset=utf-8";
                await ctx.HttpContext.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Bạn thao tác quá nhanh. Vui lòng đợi khoảng 1 phút rồi thử lại."
                }, token);
            };
        });

    private static RateLimitPartition<string> PerIp(HttpContext ctx, int permitPerMinute) =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
}
