using System.Security.Cryptography;
using IchiEShop.Identity.Infrastructure.Security;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace IchiEShop.Identity.Test.Services;

/// <summary>
/// Bộ kiểm ID token Google thật (<see cref="GoogleTokenValidator"/>) với một "Google giả": khóa RSA tự sinh đóng vai khóa
/// công khai Google. Kiểm đủ các điều Google yêu cầu: chữ ký, người phát, client ID, hạn dùng.
/// </summary>
public class GoogleTokenValidatorTests
{
    private const string ClientId = "1234-test.apps.googleusercontent.com";
    private static readonly RsaSecurityKey GoogleKey = new(RSA.Create(2048)) { KeyId = "google-test-key" };

    private static GoogleTokenValidator Validator(string clientId = ClientId)
    {
        var config = new OpenIdConnectConfiguration();
        config.SigningKeys.Add(GoogleKey);
        return new GoogleTokenValidator(Options.Create(new GoogleAuthOptions { ClientId = clientId }),
            NullLogger<GoogleTokenValidator>.Instance, new StaticConfigurationManager<OpenIdConnectConfiguration>(config));
    }

    private static string Token(string issuer = "https://accounts.google.com", string audience = ClientId,
        DateTime? expires = null, SecurityKey? key = null, object? emailVerified = null)
    {
        var now = DateTime.UtcNow;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = now.AddMinutes(-70),
            NotBefore = now.AddMinutes(-70),
            Expires = expires ?? now.AddMinutes(50),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = "109876543210987654321",
                ["email"] = "khach@gmail.com",
                ["email_verified"] = emailVerified ?? true,
                ["name"] = "Khách Gmail"
            },
            SigningCredentials = new SigningCredentials(key ?? GoogleKey, SecurityAlgorithms.RsaSha256)
        });
    }

    [Fact]
    public async Task ValidGoogleToken_ReturnsIdentity()
    {
        var id = await Validator().ValidateAsync(Token());
        Assert.NotNull(id);
        Assert.Equal("109876543210987654321", id!.Subject);
        Assert.Equal("khach@gmail.com", id.Email);
        Assert.True(id.EmailVerified);
        Assert.Equal("Khách Gmail", id.Name);

        // Google từng phát email_verified dạng chuỗi; người phát có/không có "https://" đều hợp lệ.
        var legacy = await Validator().ValidateAsync(Token(issuer: "accounts.google.com", emailVerified: "true"));
        Assert.True(legacy!.EmailVerified);
        Assert.False((await Validator().ValidateAsync(Token(emailVerified: false)))!.EmailVerified);
    }

    [Fact]
    public async Task WrongAudienceIssuerKeyOrExpired_Rejected()
    {
        var v = Validator();
        Assert.Null(await v.ValidateAsync(Token(audience: "client-cua-web-khac.apps.googleusercontent.com")));
        Assert.Null(await v.ValidateAsync(Token(issuer: "https://gia-mao.example.com")));
        Assert.Null(await v.ValidateAsync(Token(key: new RsaSecurityKey(RSA.Create(2048)) { KeyId = "google-test-key" })));
        Assert.Null(await v.ValidateAsync(Token(expires: DateTime.UtcNow.AddMinutes(-10))));
        Assert.Null(await v.ValidateAsync("khong-phai-jwt"));
    }

    [Fact]
    public async Task NoClientId_Disabled()
    {
        var v = Validator(clientId: " ");
        Assert.False(v.Enabled);
        Assert.Null(await v.ValidateAsync(Token()));
    }
}
