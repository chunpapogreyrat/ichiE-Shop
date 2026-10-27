using System.Security.Cryptography;
using IchiEShop.ServiceDefaults;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace IchiEShop.Identity.Infrastructure.Security;

/// <summary>
/// Khóa RSA ký JWT — <b>chỉ Identity service giữ khóa riêng</b>. Đọc từ <c>Jwt:SigningKey</c>: khóa riêng RSA dạng
/// PKCS#8, mã base64 một dòng (dev: user-secrets; chạy thật: biến môi trường <c>Jwt__SigningKey</c>; không bao giờ để
/// trong appsettings/git). Thiếu hoặc yếu (&lt; 2048 bit) → Identity từ chối khởi động.
/// Tạo khóa: <c>dotnet run --project src/Services/Identity/IchiEShop.Identity.Api -- --generate-signing-key</c>.
/// Các service khác lấy khóa CÔNG KHAI qua <c>/.well-known/jwks.json</c>.
/// </summary>
public sealed class JwtSigningKey
{
    public const string ConfigKey = "Jwt:SigningKey";
    public const int MinBits = 2048;

    public RsaSecurityKey Key { get; }
    public SigningCredentials Credentials { get; }

    public JwtSigningKey(IConfiguration config)
    {
        var raw = config[ConfigKey];
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException(
                $"Chưa cấu hình '{ConfigKey}' (khóa riêng RSA ký JWT). Tạo khóa: dotnet run --project src/Services/Identity/IchiEShop.Identity.Api " +
                "-- --generate-signing-key, rồi: dotnet user-secrets set \"Jwt:SigningKey\" \"<khóa>\" --project src/Services/Identity/IchiEShop.Identity.Api " +
                "(chạy thật: biến môi trường Jwt__SigningKey).");

        var rsa = RSA.Create();
        try
        {
            rsa.ImportPkcs8PrivateKey(Convert.FromBase64String(raw.Trim()), out _);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new InvalidOperationException($"'{ConfigKey}' không phải khóa riêng RSA PKCS#8 dạng base64 hợp lệ.", ex);
        }
        if (rsa.KeySize < MinBits)
            throw new InvalidOperationException($"'{ConfigKey}' quá yếu ({rsa.KeySize} bit) — cần tối thiểu {MinBits} bit.");

        Key = new RsaSecurityKey(rsa) { KeyId = KeyIds.For(rsa) };
        Credentials = new SigningCredentials(Key, SecurityAlgorithms.RsaSha256);
    }

    /// <summary>Khóa công khai dạng JWK để công bố ở <c>/.well-known/jwks.json</c> (không chứa phần bí mật).</summary>
    public JsonWebKey PublicJwk()
    {
        var p = Key.Rsa.ExportParameters(false);
        return new JsonWebKey
        {
            Kty = "RSA",
            Use = "sig",
            Alg = SecurityAlgorithms.RsaSha256,
            Kid = Key.KeyId,
            N = Base64UrlEncoder.Encode(p.Modulus),
            E = Base64UrlEncoder.Encode(p.Exponent)
        };
    }

    /// <summary>Khóa công khai dạng base64 SubjectPublicKeyInfo — giá trị cho <c>Jwt:PublicKey</c> của service khác (test / chạy không mạng).</summary>
    public string PublicKeyBase64() => Convert.ToBase64String(Key.Rsa.ExportSubjectPublicKeyInfo());

    /// <summary>Sinh khóa mới 2048 bit (PKCS#8 base64) — dùng cho lệnh <c>--generate-signing-key</c> và test.</summary>
    public static string Generate()
    {
        using var rsa = RSA.Create(MinBits);
        return Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
    }
}
