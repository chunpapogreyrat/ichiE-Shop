using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace IchiEShop.Test.TestSupport;

/// <summary>
/// Đóng vai Identity service trong test của Core (microservice G2): ký JWT RS256 bằng khóa riêng chỉ có trong test, cùng
/// dạng claim với <c>JwtTokenService</c> của Identity. Core nhận khóa công khai qua <c>Jwt:PublicKey</c>.
/// </summary>
public static class TestTokens
{
    public const string Issuer = "ichiE.Shop";
    public const string Audience = "ichiE.Shop.Client";
    public const string DefaultStamp = "test-stamp";

    private static readonly RSA Rsa = RSA.Create(2048);
    private static readonly SigningCredentials Credentials = new(new RsaSecurityKey(Rsa), SecurityAlgorithms.RsaSha256);

    /// <summary>Giá trị cho <c>Jwt:PublicKey</c> của Core.</summary>
    public static string PublicKeyBase64 { get; } = Convert.ToBase64String(Rsa.ExportSubjectPublicKeyInfo());

    /// <summary>Hai tài khoản mẫu (Id cố định như dữ liệu seed).</summary>
    public static string Admin(string stamp = DefaultStamp) => Create("admin-user", "admin", "Admin", "Admin ichiE", stamp);
    public static string Khach(string stamp = DefaultStamp) => Create("demo-user", "khach", "Customer", "Nguyễn Văn Khách", stamp);

    public static string Create(string userId, string userName, string role, string? fullName = null,
        string stamp = DefaultStamp, DateTime? issuedAt = null, SigningCredentials? signWith = null)
    {
        var iat = issuedAt ?? DateTime.UtcNow;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Name, userName),
            new(JwtRegisteredClaimNames.Email, userName.Contains('@') ? userName : $"{userName}@ichie.test"),
            new(JwtRegisteredClaimNames.Iat, new DateTimeOffset(iat).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new("fullName", fullName ?? userName),
            new("sstamp", stamp),
            new(ClaimTypes.Role, role)
        };
        var token = new JwtSecurityToken(Issuer, Audience, claims, notBefore: iat.AddMinutes(-1), expires: iat.AddHours(2),
            signingCredentials: signWith ?? Credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>Khóa lạ (không phải của Identity) — token ký bằng khóa này phải bị Core từ chối.</summary>
    public static SigningCredentials ForeignKey() => new(new RsaSecurityKey(RSA.Create(2048)), SecurityAlgorithms.RsaSha256);
}
