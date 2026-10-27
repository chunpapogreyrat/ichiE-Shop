using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Domain;
using Microsoft.Extensions.Configuration;

namespace IchiEShop.Identity.Infrastructure.Security;

public class JwtTokenService : ITokenService
{
    /// <summary>Tên claim chứa dấu bảo mật — đổi/đặt lại mật khẩu, đổi vai trò, khóa → dấu đổi → token cũ bị từ chối (C3).</summary>
    public const string StampClaim = "sstamp";

    private readonly IConfiguration _config;
    private readonly JwtSigningKey _key;

    public JwtTokenService(IConfiguration config, JwtSigningKey key)
    {
        _config = config;
        _key = key;
    }

    public (string token, DateTime expiresAt) CreateToken(AppUser user, IEnumerable<string> roles)
    {
        var jwt = _config.GetSection("Jwt");
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(int.Parse(jwt["ExpireMinutes"] ?? "120"));

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Iat, new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new("fullName", user.FullName ?? string.Empty),
            new(StampClaim, user.SecurityStamp ?? string.Empty)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: _key.Credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
