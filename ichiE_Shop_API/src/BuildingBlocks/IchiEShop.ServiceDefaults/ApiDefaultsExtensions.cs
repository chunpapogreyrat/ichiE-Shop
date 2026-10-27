using System.Security.Cryptography;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace IchiEShop.ServiceDefaults;

public static class ApiDefaultsExtensions
{
    /// <summary>
    /// Controller của một service API: kết quả bọc phong bì <see cref="ApiResponse{T}"/>, JSON giữ nguyên tiếng Việt,
    /// lỗi kiểm dữ liệu (DataAnnotations) trả 400 kèm danh sách lỗi theo trường.
    /// </summary>
    public static IMvcBuilder AddIchiEApiControllers(this IServiceCollection services)
    {
        var mvc = services.AddControllers(o => o.Filters.Add<ApiResponseWrapperFilter>())
            .AddJsonOptions(o => o.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(e => e.Value?.Errors.Count > 0)
                    .ToDictionary(e => e.Key, e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray());
                return new BadRequestObjectResult(ApiResponse<object>.Fail("Dữ liệu không hợp lệ.", errors));
            };
        });
        return mvc;
    }

    /// <summary>
    /// Xác thực JWT do <b>Identity service</b> phát (RS256). Service không giữ khóa ký — chỉ kiểm chữ ký bằng khóa công
    /// khai, nên không tự phát được token. Lấy khóa công khai theo thứ tự:
    /// <list type="number">
    /// <item><paramref name="signingKey"/> truyền vào (chính Identity service kiểm token của mình).</item>
    /// <item><c>Jwt:PublicKey</c> — khóa công khai dạng base64 (SubjectPublicKeyInfo); dùng cho test / chạy không có Identity.</item>
    /// <item><c>Jwt:MetadataAddress</c> — tài liệu OpenID của Identity (<c>/.well-known/openid-configuration</c>); khóa được
    /// tải về, lưu đệm, tự tải lại khi Identity đổi khóa (kid lạ).</item>
    /// </list>
    /// Không có nguồn nào → báo lỗi ngay lúc khởi động.
    /// </summary>
    public static IServiceCollection AddIchiEJwtAuthentication(this IServiceCollection services, IConfiguration config,
        Func<TokenValidatedContext, Task>? onTokenValidated = null, SecurityKey? signingKey = null)
    {
        var jwt = config.GetSection("Jwt");
        var publicKey = jwt["PublicKey"];
        var metadata = jwt["MetadataAddress"];
        var key = signingKey ?? (string.IsNullOrWhiteSpace(publicKey) ? null : ImportPublicKey(publicKey));
        if (key is null && string.IsNullOrWhiteSpace(metadata))
            throw new InvalidOperationException(
                "Chưa cấu hình cách kiểm JWT: đặt 'Jwt:MetadataAddress' (vd http://localhost:5111/.well-known/openid-configuration " +
                "— Identity service) hoặc 'Jwt:PublicKey'.");

        services.AddAuthentication(o =>
            {
                o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(o =>
            {
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwt["Audience"],
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidAlgorithms = new[] { SecurityAlgorithms.RsaSha256 },
                    IssuerSigningKey = key
                };
                if (key is null)
                {
                    o.MetadataAddress = metadata!;
                    o.RequireHttpsMetadata = metadata!.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                    // Identity chưa chạy lúc service này khởi động → thử tải lại sau 30 giây, không đợi mặc định 5 phút.
                    o.RefreshInterval = TimeSpan.FromSeconds(30);
                }
                if (onTokenValidated is not null)
                    o.Events = new JwtBearerEvents { OnTokenValidated = onTokenValidated };
            });
        return services;
    }

    public static RsaSecurityKey ImportPublicKey(string base64SubjectPublicKeyInfo)
    {
        var rsa = RSA.Create();
        try
        {
            rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(base64SubjectPublicKeyInfo.Trim()), out _);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new InvalidOperationException("'Jwt:PublicKey' không phải khóa công khai RSA dạng base64 hợp lệ.", ex);
        }
        return new RsaSecurityKey(rsa) { KeyId = KeyIds.For(rsa) };
    }
}

/// <summary>Mã khóa (kid) suy ra từ khóa công khai: Identity và service kiểm token tính ra cùng một giá trị.</summary>
public static class KeyIds
{
    public static string For(RSA rsa)
    {
        var hash = SHA256.HashData(rsa.ExportSubjectPublicKeyInfo());
        return Base64UrlEncoder.Encode(hash.AsSpan(0, 12).ToArray());
    }
}
