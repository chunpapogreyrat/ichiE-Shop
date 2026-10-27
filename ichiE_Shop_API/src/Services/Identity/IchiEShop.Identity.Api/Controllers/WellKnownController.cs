using IchiEShop.Identity.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace IchiEShop.Identity.Api.Controllers;

/// <summary>
/// Công bố khóa CÔNG KHAI để các service khác tự kiểm JWT (chuẩn OpenID Connect Discovery + JWKS). Service khác cấu hình
/// <c>Jwt:MetadataAddress = http://&lt;identity&gt;/.well-known/openid-configuration</c>; thư viện JwtBearer tự tải khóa, lưu
/// đệm và tải lại khi gặp token ký bằng khóa mới (kid lạ). Trả JSON thuần (JsonResult) — không bọc phong bì ApiResponse.
/// </summary>
[ApiController]
[Route(".well-known")]
public class WellKnownController : ControllerBase
{
    private readonly JwtSigningKey _key;
    private readonly IConfiguration _config;

    public WellKnownController(JwtSigningKey key, IConfiguration config)
    {
        _key = key;
        _config = config;
    }

    [HttpGet("openid-configuration")]
    public IActionResult Discovery() => new JsonResult(new Dictionary<string, object?>
    {
        ["issuer"] = _config["Jwt:Issuer"],
        // Địa chỉ theo đúng host mà bên gọi đã dùng (localhost:5111 khi chạy máy dev, identity:8080 trong Docker).
        ["jwks_uri"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/.well-known/jwks.json",
        ["id_token_signing_alg_values_supported"] = new[] { SecurityAlgorithms.RsaSha256 }
    });

    [HttpGet("jwks.json")]
    public IActionResult Jwks()
    {
        var jwk = _key.PublicJwk();
        return new JsonResult(new
        {
            keys = new[] { new { kty = jwk.Kty, use = jwk.Use, alg = jwk.Alg, kid = jwk.Kid, n = jwk.N, e = jwk.E } }
        });
    }
}
