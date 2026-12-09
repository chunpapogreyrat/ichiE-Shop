using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Mail;

/// <summary>Lấy ảnh (sản phẩm, banner) để đưa vào thư.</summary>
public interface IMailImageSource
{
    /// <summary>
    /// Trả <c>src</c> dùng trong thẻ img: <c>cid:{contentId}</c> kèm ảnh đã tải (khi gắn ảnh vào thư), hoặc URL công khai
    /// (khi <see cref="MailOptions.EmbedImages"/> = false). Trả <c>(null, null)</c> nếu không có ảnh hoặc tải lỗi —
    /// thư vẫn gửi, chỉ thiếu ảnh.
    /// </summary>
    Task<(string? Src, InlineImage? Image)> GetAsync(string? url, string contentId, CancellationToken ct = default);
}

/// <summary>
/// Tải ảnh qua HTTP rồi gắn vào thư. Ảnh seed là đường dẫn tương đối (<c>assets/images/…</c>, nằm ở wwwroot của MVC);
/// ảnh admin tải lên là URL tuyệt đối trỏ về Gateway (<c>…/uploads/…</c>). Trong Docker, container không gọi được
/// <c>localhost</c> của máy nên đổi sang địa chỉ nội bộ theo <see cref="MailOptions.AssetBaseUrl"/> / <see cref="MailOptions.UploadBaseUrl"/>.
/// </summary>
public sealed class HttpMailImageSource : IMailImageSource
{
    /// <summary>Ảnh lớn hơn mức này thì bỏ (thư quá nặng dễ bị cắt hoặc vào thư rác).</summary>
    public const int MaxBytes = 400 * 1024;

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(6) };
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
        { "image/jpeg", "image/png", "image/gif", "image/webp" };

    private readonly MailOptions _options;
    private readonly ILogger<HttpMailImageSource> _logger;

    public HttpMailImageSource(IOptions<MailOptions> options, ILogger<HttpMailImageSource> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<(string? Src, InlineImage? Image)> GetAsync(string? url, string contentId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url)) return (null, null);

        if (!_options.EmbedImages)
            return (PublicUrl(_options, url), null);

        var fetchUrl = FetchUrl(_options, url);
        if (fetchUrl is null) return (null, null);
        try
        {
            using var response = await Http.GetAsync(fetchUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            var type = response.Content.Headers.ContentType?.MediaType;
            if (!response.IsSuccessStatusCode || type is null || !AllowedTypes.Contains(type)
                || response.Content.Headers.ContentLength > MaxBytes)
            {
                _logger.LogInformation("Bỏ ảnh {Url} khỏi thư ({Status}, {Type}).", fetchUrl, (int)response.StatusCode, type);
                return (null, null);
            }
            var data = await response.Content.ReadAsByteArrayAsync(ct);
            if (data.Length > MaxBytes) return (null, null);
            return ($"cid:{contentId}", new InlineImage(contentId, data, type));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            _logger.LogInformation("Không tải được ảnh {Url} cho thư: {Error}", fetchUrl, ex.Message);
            return (null, null);
        }
    }

    /// <summary>Địa chỉ máy chủ dùng để TẢI ảnh (có thể là địa chỉ nội bộ Docker).</summary>
    public static string? FetchUrl(MailOptions o, string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var abs))
        {
            if (abs.Scheme is not ("http" or "https")) return null;
            if (!string.IsNullOrWhiteSpace(o.UploadBaseUrl) && abs.AbsolutePath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
                return o.UploadBaseUrl.TrimEnd('/') + abs.PathAndQuery;
            return abs.ToString();
        }
        if (url.Contains("..")) return null;
        var baseUrl = string.IsNullOrWhiteSpace(o.AssetBaseUrl) ? o.SiteUrl : o.AssetBaseUrl;
        return baseUrl.TrimEnd('/') + "/" + url.TrimStart('/');
    }

    /// <summary>Địa chỉ ảnh KHÁCH mở được (dùng khi không gắn ảnh vào thư).</summary>
    public static string PublicUrl(MailOptions o, string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var abs) ? abs.ToString() : MailLayout.Url(o, url);
}
