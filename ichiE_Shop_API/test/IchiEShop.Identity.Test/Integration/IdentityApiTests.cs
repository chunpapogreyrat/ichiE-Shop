using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using IchiEShop.Contracts.Identity;
using IchiEShop.Identity.Test.TestSupport;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace IchiEShop.Identity.Test.Integration;

/// <summary>
/// API của Identity service (chuyển từ Web API cũ ở microservice G2): đăng ký/đăng nhập, quản lý tài khoản, thu hồi phiên
/// (C3), quên/đặt lại mật khẩu — cộng phần mới: khóa công khai (JWKS) và sự kiện UserAccountChanged cho service khác.
/// Chạy tuần tự trong một collection (một CSDL test, một bộ đệm log Serilog).
/// </summary>
[Collection("Identity")]
public class IdentityApiTests : IClassFixture<IdentityTestFactory>
{
    private readonly IdentityTestFactory _factory;
    private readonly HttpClient _client;
    private readonly CapturingMailSender _mail;

    public IdentityApiTests(IdentityTestFactory factory)
    {
        _factory = factory;
        _mail = factory.Mail;
        _client = factory.CreateClient();
    }

    // ─────────────────────── helpers ───────────────────────────

    private static JsonElement Data(JsonDocument doc) => doc.RootElement.GetProperty("data");

    private static async Task<JsonDocument> JsonAsync(HttpResponseMessage resp) =>
        await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());

    private async Task<string> LoginAsync(string user, string pass)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new { userName = user, password = pass });
        Assert.True(resp.IsSuccessStatusCode, await resp.Content.ReadAsStringAsync());
        return Data(await JsonAsync(resp)).GetProperty("token").GetString()!;
    }

    private void SetBearer(string? token) =>
        _client.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);

    private ITestHarness Harness => _factory.Services.GetTestHarness();

    /// <summary>Sự kiện UserAccountChanged (đã qua outbox → bus) mới nhất của tài khoản thỏa điều kiện.</summary>
    private async Task<UserAccountChanged> PublishedAsync(string userId, Func<UserAccountChanged, bool>? match = null)
    {
        // Tự chờ (tối đa 15 giây; outbox đẩy sự kiện sau ~1 giây) chứ không dùng Harness.Published.Any(...): khi bus đã
        // "nhàn rỗi" một lúc, Any trả false ngay lập tức dù sự kiện sắp được gửi.
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            var found = Harness.Published.Select<UserAccountChanged>()
                .Select(m => m.Context.Message)
                .LastOrDefault(m => m.UserId == userId && (match is null || match(m)));
            if (found is not null) return found;
            Assert.True(DateTime.UtcNow < deadline, $"Không thấy sự kiện UserAccountChanged cho {userId} sau 15 giây");
            await Task.Delay(50);
        }
    }

    private async Task<string> RegisterAsync(string userName, string password = "Test@1234")
    {
        SetBearer(null);
        var reg = await _client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "IT " + userName, userName, email = $"{userName}@ichie.test", password });
        Assert.True(reg.IsSuccessStatusCode, await reg.Content.ReadAsStringAsync());
        return userName;
    }

    private async Task<string> UserIdAsync(string userName)
    {
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var list = Data(await JsonAsync(await _client.GetAsync($"/api/users?search={userName}")));
        return list.GetProperty("items").EnumerateArray().First(u => u.GetProperty("userName").GetString() == userName)
            .GetProperty("id").GetString()!;
    }

    // ─────────────────────── khóa công khai / token ───────────────────────────

    /// <summary>Service khác (Core…) kiểm token chỉ bằng tài liệu OpenID + JWKS công khai — không cần khóa riêng.</summary>
    [Fact]
    public async Task Token_VerifiableWithPublishedJwks_AndCarriesStampAndRoles()
    {
        SetBearer(null);
        var discovery = JsonDocument.Parse(await _client.GetStringAsync("/.well-known/openid-configuration")).RootElement;
        Assert.Equal("ichiE.Shop", discovery.GetProperty("issuer").GetString());
        var jwksUri = new Uri(discovery.GetProperty("jwks_uri").GetString()!);
        Assert.Equal("/.well-known/jwks.json", jwksUri.AbsolutePath);

        var jwks = JsonDocument.Parse(await _client.GetStringAsync(jwksUri.AbsolutePath)).RootElement;
        var jwk = Assert.Single(jwks.GetProperty("keys").EnumerateArray().ToList());
        Assert.Equal("RSA", jwk.GetProperty("kty").GetString());
        Assert.False(jwk.TryGetProperty("d", out _));   // không lộ phần bí mật của khóa

        var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters
        {
            Modulus = Base64UrlEncoder.DecodeBytes(jwk.GetProperty("n").GetString()),
            Exponent = Base64UrlEncoder.DecodeBytes(jwk.GetProperty("e").GetString())
        });
        var token = await LoginAsync("admin", "Admin@123");
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "ichiE.Shop",
            ValidAudience = "ichiE.Shop.Client",
            IssuerSigningKey = new RsaSecurityKey(rsa) { KeyId = jwk.GetProperty("kid").GetString() }
        });
        Assert.True(result.IsValid, result.Exception?.Message);
        var jwt = (JsonWebToken)result.SecurityToken;
        Assert.Equal("RS256", jwt.Alg);
        Assert.Equal("admin-user", jwt.Subject);
        Assert.False(string.IsNullOrEmpty(jwt.GetClaim("sstamp").Value));
        Assert.Contains(jwt.Claims, c => c.Type.EndsWith("/role") && c.Value == "Admin");

        // Token ký bằng khóa khác (vd tự ký giả) → không qua được.
        var forged = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "ichiE.Shop",
            ValidAudience = "ichiE.Shop.Client",
            IssuerSigningKey = new RsaSecurityKey(RSA.Create(2048))
        });
        Assert.False(forged.IsValid);
    }

    [Fact]
    public async Task Login_WrongPassword_400()
    {
        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new { userName = "admin", password = "WRONG_PASS_XYZ" });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    // ─────────────────────── sự kiện cho service khác ───────────────────────────

    [Fact]
    public async Task Register_PublishesAccountWithCustomerRole()
    {
        var userName = await RegisterAsync("ev" + Guid.NewGuid().ToString("N")[..8]);
        var id = await UserIdAsync(userName);

        var e = await PublishedAsync(id);
        Assert.Equal(userName, e.UserName);
        Assert.Equal("Customer", e.Role);
        Assert.Equal("Active", e.Status);
        Assert.False(string.IsNullOrEmpty(e.SecurityStamp));
        Assert.True(e.SecurityStampChangedAt > DateTime.UtcNow.AddMinutes(-5));
    }

    [Fact]
    public async Task ChangePassword_PublishesNewStamp_LockPublishesStatus()
    {
        var userName = await RegisterAsync("pw" + Guid.NewGuid().ToString("N")[..8]);
        var id = await UserIdAsync(userName);
        var first = await PublishedAsync(id);

        SetBearer(await LoginAsync(userName, "Test@1234"));
        var changed = await _client.PostAsJsonAsync("/api/auth/change-password", new { currentPassword = "Test@1234", newPassword = "Test@5678" });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var afterPassword = await PublishedAsync(id, m => m.SecurityStamp != first.SecurityStamp);
        Assert.True(afterPassword.SecurityStampChangedAt >= first.SecurityStampChangedAt);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        Assert.Equal(HttpStatusCode.OK,
            (await _client.PutAsJsonAsync($"/api/users/{id}", new { fullName = "Locked IT", role = "Customer", status = "Locked" })).StatusCode);
        var locked = await PublishedAsync(id, m => m.Status == "Locked");
        Assert.Equal("Locked IT", locked.FullName);
        SetBearer(null);
    }

    // ─────────────────────── quản lý tài khoản (chuyển từ Web API cũ) ───────────────────────────

    /// <summary>Users: chỉ Admin; tạo → đăng nhập được; khóa → không đăng nhập được; không tự khóa mình.</summary>
    [Fact]
    public async Task Users_AdminOnly_CreateLockAndSelfGuard()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/users")).StatusCode);
        SetBearer(await LoginAsync("khach", "Khach@123"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/users")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        var list = await _client.GetAsync("/api/users?search=admin");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var adminRow = Data(await JsonAsync(list)).GetProperty("items").EnumerateArray().First(u => u.GetProperty("userName").GetString() == "admin");
        Assert.Equal("Admin", adminRow.GetProperty("role").GetString());
        var adminId = adminRow.GetProperty("id").GetString()!;

        Assert.Equal(HttpStatusCode.BadRequest,   // tự khóa mình
            (await _client.PutAsJsonAsync($"/api/users/{adminId}", new { fullName = "Admin", role = "Admin", status = "Locked" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,   // tự hạ quyền
            (await _client.PutAsJsonAsync($"/api/users/{adminId}", new { fullName = "Admin", role = "Staff", status = "Active" })).StatusCode);

        var email = $"it-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/users", new { fullName = "IT", email, password = "Test@1234", role = "Root" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/users", new { fullName = "IT", email, password = "1", role = "Staff" })).StatusCode);

        var created = await _client.PostAsJsonAsync("/api/users", new { fullName = "IT User", email, password = "Test@1234", role = "Staff" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var newId = Data(await JsonAsync(created)).GetProperty("id").GetString()!;
        Assert.Equal("Staff", (await PublishedAsync(newId)).Role);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/users", new { fullName = "Dup", email, password = "Test@1234", role = "Staff" })).StatusCode);

        SetBearer(null);
        await LoginAsync(email, "Test@1234");
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var locked = await _client.PutAsJsonAsync($"/api/users/{newId}", new { fullName = "IT User", role = "Customer", status = "Locked" });
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        var lockedData = Data(await JsonAsync(locked));
        Assert.Equal("Customer", lockedData.GetProperty("role").GetString());
        Assert.Equal("Locked", lockedData.GetProperty("status").GetString());

        SetBearer(null);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/auth/login", new { userName = email, password = "Test@1234" })).StatusCode);
    }

    /// <summary>Sprint C3 (R6, R13) ở phía Identity: khóa / đổi mật khẩu / đổi vai trò làm token đang dùng hết hiệu lực ngay.</summary>
    [Fact]
    public async Task Sessions_LockedOrPasswordChangedOrRoleChanged_OldTokenRejected()
    {
        var userName = await RegisterAsync("c3" + Guid.NewGuid().ToString("N")[..8]);
        var token = await LoginAsync(userName, "Test@1234");
        SetBearer(token);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/auth/me")).StatusCode);

        var id = await UserIdAsync(userName);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/users/{id}", new { fullName = "C3 Test", role = "Customer", status = "Locked" })).StatusCode);
        SetBearer(token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/auth/me")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/users/{id}", new { fullName = "C3 Test", role = "Customer", status = "Active" })).StatusCode);
        SetBearer(token);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/auth/me")).StatusCode);   // mở khóa → phiên cũ dùng lại được

        var changed = await _client.PostAsJsonAsync("/api/auth/change-password", new { currentPassword = "Test@1234", newPassword = "Test@5678" });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var newToken = Data(await JsonAsync(changed)).GetProperty("token").GetString()!;
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/auth/me")).StatusCode);
        SetBearer(newToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/auth/me")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/users/{id}", new { fullName = "C3 Test", role = "Staff", status = "Active" })).StatusCode);
        SetBearer(newToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/auth/me")).StatusCode);
        SetBearer(null);
    }

    // ─────────────────────── quên / đặt lại mật khẩu ───────────────────────────

    /// <summary>
    /// Quên mật khẩu bằng mã OTP: email lạ và email thật đều nhận 200 (không dò được tài khoản) nhưng chỉ email thật có thư;
    /// mã sai / mã không đủ 6 số bị từ chối; đặt lại bằng mã trong thư → mật khẩu mới đăng nhập được, mật khẩu cũ hỏng,
    /// dùng lại mã lần hai bị từ chối.
    /// </summary>
    [Fact]
    public async Task ForgotPassword_EndToEnd_ResetsPasswordOnceWithOtp()
    {
        SetBearer(null);
        var email = $"forgot-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        Assert.Equal(HttpStatusCode.OK,
            (await _client.PostAsJsonAsync("/api/auth/register", new { fullName = "Forgot IT", userName = email, email, password = "Old@1234" })).StatusCode);

        var stranger = $"nobody-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email = stranger })).StatusCode);
        Assert.Null(_mail.LastCodeTo(stranger));

        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email })).StatusCode);
        var code = _mail.LastCodeTo(email);
        Assert.Matches(@"^\d{6}$", code);

        // mã không đủ 6 số → 400 kiểm dữ liệu; mã sai → 400; mật khẩu yếu → 400 nhưng không "đốt" mã
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/auth/reset-password", new { email, code = "12ab", newPassword = "New@5678" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/auth/reset-password", new { email, code = code == "000000" ? "111111" : "000000", newPassword = "New@5678" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/auth/reset-password", new { email, code, newPassword = "abcdef" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await _client.PostAsJsonAsync("/api/auth/reset-password", new { email, code, newPassword = "New@5678" })).StatusCode);

        Assert.False(string.IsNullOrEmpty(await LoginAsync(email, "New@5678")));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/auth/login", new { userName = email, password = "Old@1234" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/auth/reset-password", new { email, code, newPassword = "Third@9999" })).StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_MalformedEmail_Returns400()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "khong-phai-email" })).StatusCode);
    }

    [Fact]
    public async Task ResetPassword_WithoutRequestedCode_Returns400_AndKeepsOldPassword()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync("/api/auth/reset-password", new { email = "khach@ichie.vn", code = "123456", newPassword = "Hacked@123" })).StatusCode);
        Assert.False(string.IsNullOrEmpty(await LoginAsync("khach", "Khach@123")));
    }

    /// <summary>Lỗi chính sách mật khẩu của Identity trả về bằng tiếng Việt (đăng ký với mật khẩu quá đơn giản).</summary>
    [Fact]
    public async Task Register_WeakPassword_ReturnsVietnameseMessage()
    {
        SetBearer(null);
        var email = $"weak-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        var resp = await _client.PostAsJsonAsync("/api/auth/register", new { fullName = "Weak IT", userName = email, email, password = "abcdef" });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var message = (await JsonAsync(resp)).RootElement.GetProperty("message").GetString()!;
        Assert.Contains("Mật khẩu phải", message);
        Assert.DoesNotContain("Passwords must", message);
    }

    /// <summary>Họ tên quá dài → 400 kèm thông báo tiếng Việt (không phải lỗi lưu CSDL 500).</summary>
    [Fact]
    public async Task Register_TooLongName_400()
    {
        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = new string('x', 600), userName = "it_len_" + Guid.NewGuid().ToString("N")[..6],
            email = $"it{Guid.NewGuid():N}@test.local", password = "Test@1234"
        });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("không quá", (await JsonAsync(resp)).RootElement.GetProperty("errors").ToString());
    }

    /// <summary>
    /// Tên đăng nhập / email dài hơn cột CSDL (256) → 400, không phải 500: từ bản vá GHSA-fq9x-gv3c-8fxr, ASP.NET Identity ném
    /// lỗi khi chuẩn hóa chuỗi có dấu dài hơn 256 ký tự; trước bản vá, chuỗi dài làm tốn CPU ngay ở bước chưa đăng nhập.
    /// </summary>
    [Theory]
    [InlineData("login")]
    [InlineData("forgot-password")]
    [InlineData("reset-password")]
    public async Task TooLongAccountName_400(string action)
    {
        SetBearer(null);
        var name = new string('đ', 250) + "@ichie.test";   // 261 ký tự
        var resp = await _client.PostAsJsonAsync("/api/auth/" + action,
            new { userName = name, password = "Test@1234", email = name, code = "123456", newPassword = "Test@1234" });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("không quá 256 ký tự", (await JsonAsync(resp)).RootElement.GetProperty("errors").ToString());
    }

    [Fact]
    public async Task Health_Ok()
    {
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health")).StatusCode);
    }
}
