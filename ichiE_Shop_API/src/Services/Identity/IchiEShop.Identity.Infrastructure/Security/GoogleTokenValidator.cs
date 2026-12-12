using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.SharedKernel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace IchiEShop.Identity.Infrastructure.Security;

/// <summary>Cấu hình mục <c>Google</c>. Client ID là mã công khai (hiện cả trong trang web) — không phải bí mật.</summary>
public sealed class GoogleAuthOptions
{
    public const string Section = "Google";

    /// <summary>OAuth Client ID loại "Web application" tạo ở Google Cloud Console. Để trống = tắt đăng nhập Google.</summary>
    public string ClientId { get; set; } = string.Empty;
}

/// <summary>
/// Kiểm ID token của "Sign in with Google" theo hướng dẫn của Google: chữ ký RS256 bằng khóa công khai Google (tải từ
/// tài liệu OpenID của accounts.google.com, tự làm mới ~12 giờ/lần), người phát <c>accounts.google.com</c>, người nhận
/// đúng Client ID của shop, còn hạn. Chỉ cần Client ID — không dùng client secret.
/// Đăng ký singleton để giữ bộ đệm khóa công khai.
/// </summary>
public sealed class GoogleTokenValidator : IGoogleTokenValidator
{
    private const string Discovery = "https://accounts.google.com/.well-known/openid-configuration";
    private static readonly string[] Issuers = { "accounts.google.com", "https://accounts.google.com" };

    private readonly string _clientId;
    private readonly IConfigurationManager<OpenIdConnectConfiguration> _keys;
    private readonly ILogger<GoogleTokenValidator> _logger;
    private readonly JsonWebTokenHandler _handler = new() { MapInboundClaims = false };

    public GoogleTokenValidator(IOptions<GoogleAuthOptions> options, ILogger<GoogleTokenValidator> logger)
        : this(options, logger, new ConfigurationManager<OpenIdConnectConfiguration>(
            Discovery, new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever { RequireHttps = true }))
    { }

    /// <summary>Cho test: nguồn khóa tự cấp.</summary>
    public GoogleTokenValidator(IOptions<GoogleAuthOptions> options, ILogger<GoogleTokenValidator> logger,
        IConfigurationManager<OpenIdConnectConfiguration> keys)
    {
        _clientId = options.Value.ClientId?.Trim() ?? string.Empty;
        _logger = logger;
        _keys = keys;
    }

    public bool Enabled => _clientId.Length > 0;

    public async Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken ct = default)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(idToken)) return null;

        var result = await ValidateOnceAsync(idToken, ct);
        if (result.Exception is SecurityTokenSignatureKeyNotFoundException)
        {
            // Google vừa xoay khóa mà bộ đệm còn khóa cũ → tải lại một lần rồi thử lại.
            _keys.RequestRefresh();
            result = await ValidateOnceAsync(idToken, ct);
        }
        if (!result.IsValid)
        {
            _logger.LogWarning("ID token Google bị từ chối: {Reason}", result.Exception?.GetType().Name ?? "không rõ");
            return null;
        }

        string? Text(string name) => result.Claims.TryGetValue(name, out var v) ? v?.ToString() : null;
        var subject = Text("sub");
        if (string.IsNullOrEmpty(subject)) return null;
        var verified = result.Claims.TryGetValue("email_verified", out var ev)
                       && (ev is bool b ? b : string.Equals(ev?.ToString(), "true", StringComparison.OrdinalIgnoreCase));
        return new GoogleIdentity(subject, Text("email") ?? string.Empty, verified, Text("name"), LargerPicture(Text("picture")));
    }

    /// <summary>Google trả ảnh 96px (<c>…=s96-c</c>); đổi đuôi kích thước để lấy bản 256px cho trang Hồ sơ khỏi mờ.</summary>
    public static string? LargerPicture(string? url) =>
        url is null ? null : System.Text.RegularExpressions.Regex.Replace(url, @"=s\d+-c$", "=s256-c");

    private async Task<TokenValidationResult> ValidateOnceAsync(string idToken, CancellationToken ct)
    {
        OpenIdConnectConfiguration google;
        try
        {
            google = await _keys.GetConfigurationAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không tải được khóa công khai của Google.");
            throw new BusinessException("Chưa kết nối được tới Google, bạn thử lại sau ít phút nhé.");
        }

        return await _handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuers = Issuers,
            ValidAudience = _clientId,
            IssuerSigningKeys = google.SigningKeys,
            ValidAlgorithms = new[] { SecurityAlgorithms.RsaSha256 },
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2)
        });
    }
}
