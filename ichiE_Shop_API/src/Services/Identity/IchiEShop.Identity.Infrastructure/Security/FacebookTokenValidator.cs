using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.SharedKernel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Identity.Infrastructure.Security;

/// <summary>Cấu hình mục <c>Facebook</c>.</summary>
public sealed class FacebookAuthOptions
{
    public const string Section = "Facebook";

    /// <summary>App ID của ứng dụng tạo ở Meta for Developers (mã công khai, hiện cả trong trang web). Trống = tắt đăng nhập Facebook.</summary>
    public string AppId { get; set; } = string.Empty;

    /// <summary>
    /// App Secret — <b>tùy chọn, là bí mật</b> (chỉ đặt qua user-secrets / <c>.env</c>). Có thì mọi lời gọi Graph API kèm
    /// <c>appsecret_proof</c>; bắt buộc nếu bật "Require App Secret" trong cài đặt nâng cao của ứng dụng Facebook.
    /// </summary>
    public string AppSecret { get; set; } = string.Empty;

    /// <summary>Phiên bản Graph API. Meta giữ mỗi phiên bản khoảng 2 năm — hết hạn thì đổi sang bản mới hơn.</summary>
    public string GraphApiVersion { get; set; } = "v26.0";
}

/// <summary>
/// Kiểm access token mà Facebook JavaScript SDK trả cho trình duyệt, theo hướng dẫn "xác nhận danh tính" của Meta:
/// <list type="number">
/// <item><c>GET /app</c> bằng chính token đó → token phải thuộc <b>đúng App ID của shop</b>. Thiếu bước này, kẻ xấu
/// lấy token khách cấp cho một ứng dụng Facebook khác (của kẻ xấu) đem tới đây là đăng nhập được vào tài khoản khách.</item>
/// <item><c>GET /me?fields=id,name,email,picture</c> → mã người dùng theo ứng dụng, tên, email, ảnh đại diện (ảnh thuộc
/// quyền <c>public_profile</c>, không phải xin thêm).</item>
/// </list>
/// Token Facebook không phải JWT nên không tự kiểm chữ ký được — phải hỏi Facebook. Token nằm trong query string (cách
/// Meta ghi trong tài liệu) nên HttpClient này tắt ghi nhật ký yêu cầu (xem <c>IdentityInfrastructureExtensions</c>).
/// </summary>
public sealed class FacebookTokenValidator : IFacebookTokenValidator
{
    public const string GraphHost = "https://graph.facebook.com/";

    private readonly HttpClient _http;
    private readonly FacebookAuthOptions _options;
    private readonly ILogger<FacebookTokenValidator> _logger;

    public FacebookTokenValidator(HttpClient http, IOptions<FacebookAuthOptions> options, ILogger<FacebookTokenValidator> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    private string AppId => _options.AppId?.Trim() ?? string.Empty;

    public bool Enabled => AppId.Length > 0;

    public async Task<FacebookIdentity?> ValidateAsync(string accessToken, CancellationToken ct = default)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(accessToken)) return null;
        accessToken = accessToken.Trim();

        // 1. Token phải được cấp cho đúng ứng dụng Facebook của shop.
        using var app = await GetAsync("app", "id", accessToken, ct);
        if (app is null) return null;
        var appId = Text(app.RootElement, "id");
        if (!string.Equals(appId, AppId, StringComparison.Ordinal))
        {
            _logger.LogWarning("Access token Facebook thuộc ứng dụng khác ({AppId}) — từ chối.", appId ?? "không rõ");
            return null;
        }

        // 2. Thông tin người dùng.
        using var me = await GetAsync("me", "id,name,email,picture.width(256).height(256){url,is_silhouette}", accessToken, ct);
        if (me is null) return null;
        var id = Text(me.RootElement, "id");
        if (string.IsNullOrEmpty(id)) return null;
        var email = Text(me.RootElement, "email");
        var name = Text(me.RootElement, "name");
        var picture = PictureOf(me.RootElement);
        if (!string.IsNullOrWhiteSpace(email))
            return new FacebookIdentity(id, email.Trim(), name, PictureUrl: picture);

        // 3. Không có email → hỏi khách có cho quyền email không, để báo đúng cách sửa (bấm lại & giữ quyền, hay thêm
        //    email trên Facebook).
        var emailStatus = await EmailPermissionStatusAsync(accessToken, ct);
        _logger.LogInformation("Facebook không trả email; quyền email của khách: {Status}.", emailStatus ?? "chưa xin");
        return new FacebookIdentity(id, null, name, EmailGranted: emailStatus == "granted", PictureUrl: picture);
    }

    /// <returns>Địa chỉ ảnh; <c>null</c> khi khách dùng hình người mặc định của Facebook (không đáng lấy).</returns>
    private static string? PictureOf(JsonElement me)
    {
        if (!me.TryGetProperty("picture", out var p) || p.ValueKind != JsonValueKind.Object
            || !p.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
            return null;
        var isDefault = data.TryGetProperty("is_silhouette", out var s) && s.ValueKind == JsonValueKind.True;
        return isDefault ? null : Text(data, "url");
    }

    /// <returns><c>granted</c> / <c>declined</c> / <c>expired</c>, hoặc <c>null</c> khi chưa xin hay không đọc được.</returns>
    private async Task<string?> EmailPermissionStatusAsync(string accessToken, CancellationToken ct)
    {
        try
        {
            using var perms = await GetAsync("me/permissions", "permission,status", accessToken, ct);
            if (perms is null || !perms.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                return null;
            return data.EnumerateArray()
                .Where(p => Text(p, "permission") == "email")
                .Select(p => Text(p, "status"))
                .FirstOrDefault();
        }
        catch (BusinessException)
        {
            return null;   // chỉ để chọn câu thông báo — Facebook lỗi lúc này thì coi như chưa rõ
        }
    }

    /// <returns>JSON khi Facebook trả 200; <c>null</c> khi Facebook từ chối token (4xx — sai, hết hạn, bị thu hồi).</returns>
    /// <exception cref="BusinessException">Không gọi được Facebook (mạng, 5xx, quá giờ).</exception>
    private async Task<JsonDocument?> GetAsync(string path, string fields, string accessToken, CancellationToken ct)
    {
        var url = $"{GraphHost}{Uri.EscapeDataString(_options.GraphApiVersion.Trim())}/{path}" +
                  $"?fields={Uri.EscapeDataString(fields)}&access_token={Uri.EscapeDataString(accessToken)}";
        if (!string.IsNullOrWhiteSpace(_options.AppSecret))
            url += "&appsecret_proof=" + AppSecretProof(accessToken, _options.AppSecret.Trim());

        HttpResponseMessage resp;
        try
        {
            resp = await _http.GetAsync(url, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            _logger.LogError("Không gọi được Facebook Graph API ({Path}): {Error}", path, ex.GetType().Name);
            throw new BusinessException("Chưa kết nối được tới Facebook, bạn thử lại sau ít phút nhé.");
        }

        using (resp)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (resp.IsSuccessStatusCode)
                return JsonDocument.Parse(body);

            if ((int)resp.StatusCode >= 500 || resp.StatusCode == HttpStatusCode.TooManyRequests)
            {
                _logger.LogError("Facebook Graph API {Path} trả {Status}.", path, (int)resp.StatusCode);
                throw new BusinessException("Chưa kết nối được tới Facebook, bạn thử lại sau ít phút nhé.");
            }

            _logger.LogWarning("Facebook từ chối access token ở {Path}: {Status} {Error}", path, (int)resp.StatusCode, ErrorOf(body));
            return null;
        }
    }

    /// <summary><c>appsecret_proof</c> = HMAC-SHA256 của access token, khóa là App Secret, viết hex thường.</summary>
    public static string AppSecretProof(string accessToken, string appSecret) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), Encoding.UTF8.GetBytes(accessToken)));

    private static string? Text(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    /// <summary>Lấy mã + loại lỗi của Facebook để ghi nhật ký (không ghi cả thân phản hồi).</summary>
    private static string ErrorOf(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err))
            {
                var code = err.TryGetProperty("code", out var c) ? c.ToString() : "?";
                var type = err.TryGetProperty("type", out var t) ? t.ToString() : "?";
                return $"{type} #{code}";
            }
        }
        catch (JsonException) { }
        return "không rõ";
    }
}
