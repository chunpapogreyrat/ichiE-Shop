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

    [Fact]
    public async Task PermissionGrantedButNoEmailOnFacebook_ExplainsHowToAddEmail()
    {
        // Khách đã cho quyền email nhưng tài khoản Facebook không có email → bấm lại vô ích, chỉ đường thêm email.
        var message = await ErrorAsync(await FacebookAsync(Facebook.Issue("fb-no-email-acc", null, emailGranted: true)));
        Assert.Contains("chưa có email đã xác nhận", message);
        Assert.Contains("Trung tâm tài khoản", message);

        // Tài khoản đã liên kết thì vẫn vào được dù Facebook không trả email.
        await DataAsync(await FacebookAsync(Facebook.Issue("fb-linked-noemail", "lk.noemail@ichie.test")));
        var again = await DataAsync(await FacebookAsync(Facebook.Issue("fb-linked-noemail", null, emailGranted: true)));
        Assert.Equal("SignedIn", again.GetProperty("status").GetString());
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
