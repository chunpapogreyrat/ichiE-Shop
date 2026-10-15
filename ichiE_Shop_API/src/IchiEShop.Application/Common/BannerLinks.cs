namespace IchiEShop.Application.Common;

/// <summary>
/// Quy tắc liên kết của banner (Sprint B5). Banner hiển thị cho MỌI khách nên chỉ nhận đường dẫn nội bộ ("/...")
/// hoặc http(s):// — chặn "javascript:", "data:"… dù chỉ admin nhập. Dữ liệu seed cũ mang link kiểu web tĩnh
/// ("products.html?category=gundam") → quy về trang MVC tương ứng khi hiển thị.
/// </summary>
public static class BannerLinks
{
    public static bool IsAllowed(string? link)
    {
        if (string.IsNullOrWhiteSpace(link)) return true;
        var l = link.Trim();
        if (l.StartsWith("//")) return false;   // URL không giao thức trỏ sang tên miền khác
        return l.StartsWith('/')
            || l.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || l.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || IsLegacyStatic(l);
    }

    /// <summary>Link dùng được trên MVC: rỗng → null; "products.html?x" → "/Products?x"; "index.html" → "/".</summary>
    public static string? Normalize(string? link)
    {
        if (string.IsNullOrWhiteSpace(link)) return null;
        var l = link.Trim();
        if (!IsLegacyStatic(l)) return IsAllowed(l) ? l : null;

        var q = l.IndexOf('?');
        var page = (q < 0 ? l : l[..q]).ToLowerInvariant();
        var query = q < 0 ? "" : l[q..];
        return page switch
        {
            "products.html" => "/Products" + query,
            "community.html" => "/Community" + query,
            "about.html" => "/Home/About",
            "contact.html" => "/Home/Contact",
            _ => "/"
        };
    }

    private static bool IsLegacyStatic(string l) =>
        !l.Contains("://") && !l.StartsWith('/') && l.Split('?')[0].EndsWith(".html", StringComparison.OrdinalIgnoreCase)
        && l.Split('?')[0].All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.');
}
