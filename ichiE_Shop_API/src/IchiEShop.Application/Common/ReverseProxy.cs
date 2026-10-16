using System.Net;

namespace IchiEShop.Application.Common;

/// <summary>
/// Chạy sau proxy (Cloudflare) — cấu hình <c>ReverseProxy:Mode</c> trong appsettings / biến môi trường
/// <c>ReverseProxy__Mode</c>:
/// <list type="bullet">
/// <item><c>None</c> (mặc định, máy dev): dùng IP kết nối trực tiếp, không tin header chuyển tiếp nào.</item>
/// <item><c>Cloudflare</c>: IP khách lấy từ header <c>CF-Connecting-IP</c>, giao thức từ <c>X-Forwarded-Proto</c> —
/// CHỈ khi kết nối đến từ dải IP của Cloudflare hoặc từ chính máy (cloudflared/Tunnel chạy cùng máy). Request từ
/// nơi khác tự gắn các header này sẽ bị bỏ qua, nên không lách được giới hạn tần suất.</item>
/// </list>
/// Không có bước này thì sau Cloudflare mọi request đều mang IP của Cloudflare: bộ giới hạn tần suất (đếm theo IP)
/// sẽ gộp toàn bộ khách làm một — vài người gửi form là cả shop bị chặn.
/// </summary>
public static class ReverseProxy
{
    public const string ModeKey = "ReverseProxy:Mode";
    public const string ExtraNetworksKey = "ReverseProxy:ExtraTrustedNetworks";
    public const string CloudflareClientIpHeader = "CF-Connecting-IP";

    /// <summary>
    /// Dải IP của Cloudflare, lấy từ https://www.cloudflare.com/ips/ (ips-v4, ips-v6) ngày 16/10/2026.
    /// Cloudflare hiếm khi đổi nhưng có thể đổi — đối chiếu lại trước khi triển khai; dải mới thêm được qua
    /// <c>ReverseProxy:ExtraTrustedNetworks</c> mà không cần sửa code.
    /// </summary>
    public static readonly IReadOnlyList<string> CloudflareRanges = new[]
    {
        "173.245.48.0/20", "103.21.244.0/22", "103.22.200.0/22", "103.31.4.0/22", "141.101.64.0/18",
        "108.162.192.0/18", "190.93.240.0/20", "188.114.96.0/20", "197.234.240.0/22", "198.41.128.0/17",
        "162.158.0.0/15", "104.16.0.0/13", "104.24.0.0/14", "172.64.0.0/13", "131.0.72.0/22",
        "2400:cb00::/32", "2606:4700::/32", "2803:f800::/32", "2405:b500::/32", "2405:8100::/32",
        "2a06:98c0::/29", "2c0f:f248::/32"
    };

    /// <summary>Chính máy chủ: cloudflared (Cloudflare Tunnel) chạy cùng máy chuyển request tới app qua localhost.</summary>
    public static readonly IReadOnlyList<string> Loopback = new[] { "127.0.0.0/8", "::1/128" };

    public static bool IsCloudflare(string? mode) => string.Equals(mode?.Trim(), "Cloudflare", StringComparison.OrdinalIgnoreCase);

    /// <summary>Mạng được tin là proxy: dải Cloudflare + localhost + dải bổ sung trong cấu hình. Dải viết sai → báo lỗi ngay lúc khởi động.</summary>
    public static IReadOnlyList<IPNetwork> TrustedNetworks(IEnumerable<string>? extra = null)
    {
        var all = CloudflareRanges.Concat(Loopback).Concat(extra ?? Array.Empty<string>())
            .Select(s => s.Trim()).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);
        return all.Select(s => IPNetwork.TryParse(s, out var n)
            ? n
            : throw new InvalidOperationException($"Cấu hình {ExtraNetworksKey} có dải IP không hợp lệ: '{s}'.")).ToList();
    }
}
