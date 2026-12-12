using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using IchiEShop.Contracts.Identity;
using IchiEShop.Identity.Test.TestSupport;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Identity.Test.Integration;

/// <summary>
/// Đăng nhập / đăng ký bằng Facebook (<c>POST /api/auth/facebook</c>) — cùng luồng tài khoản với Google: tạo tài khoản mới,
/// đăng nhập lại theo mã Facebook, thiếu email, liên kết với tài khoản mật khẩu (bắt nhập mật khẩu), tài khoản tạo bằng
/// Google chưa có mật khẩu, chặn quản trị / bị khóa. Token Facebook là giả (<see cref="FakeFacebookTokenValidator"/>).
/// </summary>
[Collection("Identity")]
public class FacebookLoginTests : IClassFixture<IdentityTestFactory>
{
    private readonly IdentityTestFactory _factory;
    private readonly HttpClient _client;
    private FakeFacebookTokenValidator Facebook => _factory.Facebook;

    public FacebookLoginTests(IdentityTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        factory.Facebook.Enabled = true;
        factory.Google.Enabled = true;
    }

    private static async Task<JsonElement> DataAsync(HttpResponseMessage resp)
    {
        var body = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, body);
        return JsonDocument.Parse(body).RootElement.GetProperty("data");
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage resp)
    {
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement.GetProperty("message").GetString()!;
    }

    private Task<HttpResponseMessage> FacebookAsync(string accessToken, string? password = null)
    {
        _client.DefaultRequestHeaders.Authorization = null;
        return _client.PostAsJsonAsync("/api/auth/facebook", new { accessToken, password });
    }

    private async Task<HttpResponseMessage> LoginAsync(string userName, string password)
    {
        _client.DefaultRequestHeaders.Authorization = null;
        return await _client.PostAsJsonAsync("/api/auth/login", new { userName, password });
    }

    private async Task RegisterAsync(string userName, string email, string password)
    {
        _client.DefaultRequestHeaders.Authorization = null;
        var resp = await _client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "IT " + userName, userName, email, password });
        Assert.True(resp.IsSuccessStatusCode, await resp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task NewEmail_CreatesCustomer_ThenSignsInBySubject()
    {
        var first = await DataAsync(await FacebookAsync(Facebook.Issue("fb-new-1", "Fb.Moi@ichie.test", "Khách Facebook Mới")));
        Assert.Equal("Created", first.GetProperty("status").GetString());
        var auth = first.GetProperty("auth");
        Assert.False(string.IsNullOrEmpty(auth.GetProperty("token").GetString()));
        Assert.Equal("fb.moi@ichie.test", auth.GetProperty("userName").GetString());
        Assert.Equal("Khách Facebook Mới", auth.GetProperty("fullName").GetString());
        Assert.Equal(new[] { "Customer" }, auth.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ToArray());
        Assert.False(auth.GetProperty("hasPassword").GetBoolean());
        Assert.Equal("Facebook", Assert.Single(auth.GetProperty("externalLogins").EnumerateArray().ToList()).GetString());

        // Tài khoản mới phải tới được Core (sự kiện UserAccountChanged qua outbox) như đăng ký thường.
        var harness = _factory.Services.GetTestHarness();
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!harness.Published.Select<UserAccountChanged>().Any(m => m.Context.Message.Email == "Fb.Moi@ichie.test"))
        {
            Assert.True(DateTime.UtcNow < deadline, "Không thấy sự kiện UserAccountChanged của tài khoản Facebook mới");
            await Task.Delay(50);
        }

        // Lần sau: cùng mã Facebook → vào đúng tài khoản đó, kể cả khi khách đã bỏ quyền email.
        var again = await DataAsync(await FacebookAsync(Facebook.Issue("fb-new-1", null)));
        Assert.Equal("SignedIn", again.GetProperty("status").GetString());
        Assert.Equal("fb.moi@ichie.test", again.GetProperty("auth").GetProperty("userName").GetString());
    }

    [Fact]
    public async Task NoEmail_ReturnsEmailRequired_WithoutCreatingAccount()
    {
        var resp = await DataAsync(await FacebookAsync(Facebook.Issue("fb-no-email", null, "Chỉ Có SĐT")));
        Assert.Equal("EmailRequired", resp.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, resp.GetProperty("auth").ValueKind);

        // Bấm lại và cho quyền email → tạo tài khoản bình thường (không kẹt vì lần trước).
        var created = await DataAsync(await FacebookAsync(Facebook.Issue("fb-no-email", "co.email.roi@ichie.test")));
        Assert.Equal("Created", created.GetProperty("status").GetString());
    }

    private Task<HttpResponseMessage> TypedAsync(string accessToken, string email, string? code = null, string? password = null)
    {
        _client.DefaultRequestHeaders.Authorization = null;
        return _client.PostAsJsonAsync("/api/auth/facebook", new { accessToken, email, code, password });
    }

    private static string Wrong(string code) => code == "000000" ? "111111" : "000000";

    /// <summary>Xin mã cho email khách nhập và lấy mã trong thư.</summary>
    private async Task<string> CodeAsync(string token, string email)
    {
        var sent = await DataAsync(await TypedAsync(token, email));
        Assert.Equal("CodeSent", sent.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, sent.GetProperty("auth").ValueKind);
        return _factory.Mail.LastCodeTo(email)!;
    }

    [Fact]
    public async Task NoEmailFromFacebook_TypedNewEmail_CodeProvesIt_ThenAccountCreated()
    {
        // Đã cho quyền email mà Facebook vẫn không trả (gặp thật 12/12/2026) → hỏi email như khi bỏ quyền.
        var token = Facebook.Issue("fb-otp-new", null, "Khách Không Email", emailGranted: true);
        Assert.Equal("EmailRequired", (await DataAsync(await FacebookAsync(token))).GetProperty("status").GetString());

        var code = await CodeAsync(token, "otp.moi@ichie.test");
        Assert.DoesNotContain(code, _factory.Mail.Sent.Last(m => m.To == "otp.moi@ichie.test").Subject);

        Assert.Contains("không đúng", await ErrorAsync(await TypedAsync(token, "otp.moi@ichie.test", Wrong(code))));
        // Mã gắn với đúng email và đúng tài khoản Facebook đã xin.
        Assert.Contains("không đúng", await ErrorAsync(await TypedAsync(token, "nguoi.khac@ichie.test", code)));
        var otherFacebook = Facebook.Issue("fb-otp-thief", null);
        Assert.Contains("không đúng", await ErrorAsync(await TypedAsync(otherFacebook, "otp.moi@ichie.test", code)));

        var created = await DataAsync(await TypedAsync(token, "otp.moi@ichie.test", code));
        Assert.Equal("Created", created.GetProperty("status").GetString());
        Assert.Equal("otp.moi@ichie.test", created.GetProperty("auth").GetProperty("userName").GetString());

        // Lần sau vào thẳng dù Facebook vẫn không trả email; mã cũ không dùng lại được cho Facebook khác.
        Assert.Equal("SignedIn", (await DataAsync(await FacebookAsync(Facebook.Issue("fb-otp-new", null, emailGranted: true))))
            .GetProperty("status").GetString());
    }

    [Fact]
    public async Task TypedEmail_OfGoogleAccountWithoutPassword_LinksRightAfterCode()
    {
        _client.DefaultRequestHeaders.Authorization = null;
        var google = await DataAsync(await _client.PostAsJsonAsync("/api/auth/google",
            new { idToken = _factory.Google.Issue("g-otp", "otp.google@ichie.test") }));
        var token = Facebook.Issue("fb-otp-google", null, emailGranted: true);

        var linked = await DataAsync(await TypedAsync(token, "otp.google@ichie.test", await CodeAsync(token, "otp.google@ichie.test")));

        Assert.Equal("Linked", linked.GetProperty("status").GetString());
        Assert.Equal(google.GetProperty("auth").GetProperty("userName").GetString(), linked.GetProperty("auth").GetProperty("userName").GetString());
        Assert.Equal(new[] { "Facebook", "Google" }, linked.GetProperty("auth").GetProperty("externalLogins")
            .EnumerateArray().Select(x => x.GetString()).OrderBy(x => x).ToArray());
    }

    [Fact]
    public async Task TypedEmail_OfPasswordAccount_CodeAloneIsNotEnough_PasswordStillRequired()
    {
        // Ai cũng đăng ký được bằng email người khác (đăng ký không xác minh email) → mã đúng vẫn phải biết mật khẩu, nếu không
        // chủ hộp thư sẽ rơi vào tài khoản kẻ khác đang biết mật khẩu.
        await RegisterAsync("otppw", "otp.matkhau@ichie.test", "Test@1234");
        var token = Facebook.Issue("fb-otp-pw", null);
        var code = await CodeAsync(token, "otp.matkhau@ichie.test");

        var pending = await DataAsync(await TypedAsync(token, "otp.matkhau@ichie.test", code));
        Assert.Equal("LinkRequired", pending.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, pending.GetProperty("auth").ValueKind);

        // Biết mật khẩu nhưng không có mã thì cũng không qua được.
        Assert.Contains("không đúng", await ErrorAsync(await TypedAsync(token, "otp.matkhau@ichie.test", Wrong(code), "Test@1234")));
        Assert.Contains("Mật khẩu chưa đúng", await ErrorAsync(await TypedAsync(token, "otp.matkhau@ichie.test", code, "Sai@1234")));
        Assert.Equal("Linked", (await DataAsync(await TypedAsync(token, "otp.matkhau@ichie.test", code, "Test@1234")))
            .GetProperty("status").GetString());
    }

    [Fact]
    public async Task TypedEmail_StaffGetsCodeLikeAnyoneElse_ButIsRefusedAfterwards()
    {
        // Bước gửi mã không được tiết lộ email nào là của quản trị; chỉ người có mã (chủ hộp thư) mới thấy lời từ chối.
        var token = Facebook.Issue("fb-otp-admin", null);
        var code = await CodeAsync(token, "admin@ichie.vn");
        Assert.Contains("quản trị", await ErrorAsync(await TypedAsync(token, "admin@ichie.vn", code, "Admin@123")));
    }

    [Fact]
    public async Task EmailFromFacebook_WinsOverTypedEmail()
    {
        // Facebook có trả email thì không cho thay bằng email khác để lách bước xác nhận.
        var created = await DataAsync(await TypedAsync(Facebook.Issue("fb-real-mail", "that@ichie.test"), "gia@ichie.test"));
        Assert.Equal("Created", created.GetProperty("status").GetString());
        Assert.Equal("that@ichie.test", created.GetProperty("email").GetString());
        Assert.Null(_factory.Mail.LastCodeTo("gia@ichie.test"));
    }

    [Fact]
    public async Task ExistingPasswordAccount_RequiresPasswordToLink_AndCanHaveBothGoogleAndFacebook()
    {
        await RegisterAsync("fblink", "fblink@ichie.test", "Test@1234");
        var token = Facebook.Issue("fb-link-1", "FbLink@ichie.test");

        var pending = await DataAsync(await FacebookAsync(token));
        Assert.Equal("LinkRequired", pending.GetProperty("status").GetString());
        Assert.Equal("FbLink@ichie.test", pending.GetProperty("email").GetString());

        Assert.Contains("liên kết Facebook sau", await ErrorAsync(await FacebookAsync(token, "Sai@1234")));

        var linked = await DataAsync(await FacebookAsync(token, "Test@1234"));
        Assert.Equal("Linked", linked.GetProperty("status").GetString());
        Assert.Equal("fblink", linked.GetProperty("auth").GetProperty("userName").GetString());

        // Liên kết thêm Google vào cùng tài khoản (cũng phải nhập mật khẩu một lần).
        var googleToken = _factory.Google.Issue("g-fblink", "fblink@ichie.test");
        _client.DefaultRequestHeaders.Authorization = null;
        var viaGoogle = await DataAsync(await _client.PostAsJsonAsync("/api/auth/google",
            new { idToken = googleToken, password = "Test@1234" }));
        Assert.Equal("Linked", viaGoogle.GetProperty("status").GetString());
        Assert.Equal(new[] { "Facebook", "Google" }, viaGoogle.GetProperty("auth").GetProperty("externalLogins")
            .EnumerateArray().Select(x => x.GetString()).OrderBy(x => x).ToArray());

        // Từ giờ bấm Facebook là vào thẳng; Facebook khác cùng email không chiếm được.
        Assert.Equal("SignedIn", (await DataAsync(await FacebookAsync(Facebook.Issue("fb-link-1", "fblink@ichie.test"))))
            .GetProperty("status").GetString());
        Assert.Contains("tài khoản Facebook khác",
            await ErrorAsync(await FacebookAsync(Facebook.Issue("fb-link-2", "fblink@ichie.test"), "Test@1234")));
    }

    [Fact]
    public async Task AccountCreatedByGoogle_WithoutPassword_GetsGuidanceInsteadOfPasswordPrompt()
    {
        _client.DefaultRequestHeaders.Authorization = null;
        await DataAsync(await _client.PostAsJsonAsync("/api/auth/google",
            new { idToken = _factory.Google.Issue("g-only", "chi.google@ichie.test") }));

        var message = await ErrorAsync(await FacebookAsync(Facebook.Issue("fb-g-only", "chi.google@ichie.test")));
        Assert.Contains("đăng nhập bằng Google", message);
        Assert.Contains("Đặt mật khẩu", message);
    }

    [Fact]
    public async Task StaffLockedInvalidAndDisabled_AreRefused()
    {
        // Quản trị (seed) không đăng nhập bằng Facebook, kể cả biết mật khẩu.
        Assert.Contains("quản trị", await ErrorAsync(await FacebookAsync(Facebook.Issue("fb-admin", "admin@ichie.vn"), "Admin@123")));

        // Khách đã liên kết Facebook rồi bị khóa → bị chặn.
        await DataAsync(await FacebookAsync(Facebook.Issue("fb-lock", "khoa.facebook@ichie.test")));
        var adminLogin = await DataAsync(await LoginAsync("admin", "Admin@123"));
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", adminLogin.GetProperty("token").GetString());
        var users = await DataAsync(await _client.GetAsync("/api/users?search=khoa.facebook"));
        var id = users.GetProperty("items").EnumerateArray().Single().GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/users/{id}",
            new { fullName = "Khóa Facebook", role = "Customer", status = "Locked" })).StatusCode);
        Assert.Contains("đã bị kho", await ErrorAsync(await FacebookAsync(Facebook.Issue("fb-lock", "khoa.facebook@ichie.test"))));

        Assert.Contains("Phiên đăng nhập Facebook không hợp lệ", await ErrorAsync(await FacebookAsync("token-gia-mao")));

        var token = Facebook.Issue("fb-off", "tat.facebook@ichie.test");
        Facebook.Enabled = false;
        try
        {
            Assert.Contains("Facebook chưa được bật", await ErrorAsync(await FacebookAsync(token)));
        }
        finally
        {
            Facebook.Enabled = true;
        }
    }
}
