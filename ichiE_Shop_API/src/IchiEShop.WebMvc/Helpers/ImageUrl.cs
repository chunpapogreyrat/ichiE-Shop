namespace IchiEShop.WebMvc.Helpers;

/// <summary>
/// Chuẩn hóa URL ảnh để hiển thị. Ảnh seed là đường dẫn TƯƠNG ĐỐI (vd "assets/images/products/…"), phục vụ từ
/// chính wwwroot của WebMvc. Ảnh người dùng tải lên (Sprint B4) là URL TUYỆT ĐỐI trỏ về Web API — khác origin
/// (:5100 so với :5200) nên không thể coi như đường dẫn tương đối, kẻo thành "/http://localhost:5100/…" sai.
/// </summary>
public static class ImageUrl
{
    public const string Placeholder = "/assets/images/placeholder.svg";

    public static string Resolve(string? url, string placeholder = Placeholder)
    {
        if (string.IsNullOrWhiteSpace(url)) return placeholder;
        return IsAbsolute(url) ? url : "/" + url.TrimStart('/');
    }

    public static bool IsAbsolute(string url) =>
        url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
}
