namespace IchiEShop.ServiceDefaults;

/// <summary>
/// Header bảo mật cơ bản gắn vào mọi phản hồi của Gateway, các service và Web MVC (audit 2026-10-16):
/// <list type="bullet">
/// <item><c>X-Content-Type-Options: nosniff</c> — trình duyệt không "đoán" lại loại file (ảnh tải lên luôn là ảnh).</item>
/// <item><c>X-Frame-Options: SAMEORIGIN</c> — chặn nhúng trang vào iframe của site khác (clickjacking trang Admin).</item>
/// <item><c>Referrer-Policy: strict-origin-when-cross-origin</c> — không gửi đường dẫn đầy đủ (có thể chứa mã đơn) sang site khác.</item>
/// </list>
/// Content-Security-Policy chỉ cần cho trang HTML nên đặt riêng ở Web MVC (Helpers/ContentSecurityPolicy).
/// </summary>
public static class SecurityHeaders
{
    public static readonly IReadOnlyDictionary<string, string> Values = new Dictionary<string, string>
    {
        ["X-Content-Type-Options"] = "nosniff",
        ["X-Frame-Options"] = "SAMEORIGIN",
        ["Referrer-Policy"] = "strict-origin-when-cross-origin"
    };
}
