namespace IchiEShop.WebMvc.Helpers;

/// <summary>
/// Content-Security-Policy của website: trình duyệt chỉ tải script / kiểu / khung nhúng từ các nguồn shop đang dùng.
/// <para>Giới hạn đã biết: còn <c>'unsafe-inline'</c> vì giao diện có script và onerror nội tuyến, nên CSP này chặn script
/// tải từ site lạ, nhúng khung, đổi &lt;base&gt; và plugin, chứ chưa chặn script chèn thẳng vào trang (phần đó do Razor
/// tự mã hóa HTML đảm nhiệm).</para>
/// <para>Không đặt <c>form-action</c>: Chrome áp nó cho cả chuyển hướng sau khi gửi form, sẽ chặn bước sang VNPay / ZaloPay.</para>
/// </summary>
public static class ContentSecurityPolicy
{
    public static string Build(string? uploadBaseUrl)
    {
        // Máy dev: ảnh tải lên nằm ở Gateway http://localhost:5100 (khác origin, không phải https).
        var api = Uri.TryCreate(uploadBaseUrl, UriKind.Absolute, out var u) ? " " + u.GetLeftPart(UriPartial.Authority) : "";
        return string.Join("; ",
            "default-src 'self'",
            "script-src 'self' 'unsafe-inline' https://accounts.google.com https://connect.facebook.net",
            "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://cdnjs.cloudflare.com https://accounts.google.com",
            "font-src 'self' data: https://fonts.gstatic.com https://cdnjs.cloudflare.com",
            "img-src 'self' data: blob: https:" + api,
            "connect-src 'self' https://accounts.google.com https://*.facebook.com https://*.facebook.net",
            "frame-src 'self' https://www.google.com https://maps.google.com https://accounts.google.com https://*.facebook.com",
            "object-src 'none'",
            "base-uri 'self'",
            "frame-ancestors 'self'");
    }
}
