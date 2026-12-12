using IchiEShop.Identity.Application.Interfaces;

namespace IchiEShop.Identity.Infrastructure.Avatars;

/// <summary>
/// Tải ảnh đại diện từ máy chủ ảnh của Google / Facebook. Chỉ gọi HTTPS tới đúng các tên miền ảnh của họ, kể cả khi bị chuyển
/// hướng (HttpClient tắt tự chuyển hướng) → không thể bị lợi dụng để gọi vào mạng nội bộ (SSRF).
/// </summary>
public sealed class ExternalAvatarDownloader : IExternalAvatarDownloader
{
    private static readonly string[] AllowedDomains = ["googleusercontent.com", "fbcdn.net", "fbsbx.com"];
    private const int MaxRedirects = 3;

    private readonly HttpClient _http;
    public ExternalAvatarDownloader(HttpClient http) => _http = http;

    public static bool IsAllowed(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && string.IsNullOrEmpty(uri.UserInfo)
        && AllowedDomains.Any(d => uri.Host.EndsWith("." + d, StringComparison.OrdinalIgnoreCase));

    public async Task<byte[]?> DownloadAsync(string url, int maxBytes, CancellationToken ct = default)
    {
        // Hạn chung cho cả đọc nội dung: HttpClient.Timeout chỉ tính tới lúc nhận header (ResponseHeadersRead).
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(5));   // khách đang chờ đăng nhập

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return null;
        for (var hop = 0; hop <= MaxRedirects; hop++)
        {
            if (!IsAllowed(uri)) return null;
            using var resp = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, limit.Token);
            if ((int)resp.StatusCode is >= 300 and < 400 && resp.Headers.Location is { } next)
            {
                uri = new Uri(uri, next);
                continue;
            }
            if (!resp.IsSuccessStatusCode || resp.Content.Headers.ContentLength > maxBytes) return null;

            await using var body = await resp.Content.ReadAsStreamAsync(limit.Token);
            using var buffer = new MemoryStream();
            var chunk = new byte[16 * 1024];
            int n;
            while ((n = await body.ReadAsync(chunk, limit.Token)) > 0)
            {
                if (buffer.Length + n > maxBytes) return null;
                buffer.Write(chunk, 0, n);
            }
            return buffer.ToArray();
        }
        return null;
    }
}
