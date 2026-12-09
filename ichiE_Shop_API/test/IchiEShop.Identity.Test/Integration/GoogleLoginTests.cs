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
/// Đăng nhập / đăng ký bằng Google (<c>POST /api/auth/google</c>): tạo tài khoản mới, đăng nhập lại theo mã Google,
/// liên kết với tài khoản mật khẩu có sẵn (bắt nhập mật khẩu — chống chiếm tài khoản trước), chặn quản trị / bị khóa,
/// và đặt mật khẩu lần đầu cho tài khoản tạo bằng Google. Token Google là giả (<see cref="FakeGoogleTokenValidator"/>).
/// </summary>
[Collection("Identity")]
public class GoogleLoginTests : IClassFixture<IdentityTestFactory>
{
    private readonly IdentityTestFactory _factory;
    private readonly HttpClient _client;
    private FakeGoogleTokenValidator Google => _factory.Google;

    public GoogleLoginTests(IdentityTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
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

    private Task<HttpResponseMessage> GoogleAsync(string idToken, string? password = null)
    {
        _client.DefaultRequestHeaders.Authorization = null;
        return _client.PostAsJsonAsync("/api/auth/google", new { idToken, password });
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
    public async Task NewEmail_CreatesCustomerWithoutPassword_ThenSignsInBySubject()
    {
        var first = await DataAsync(await GoogleAsync(Google.Issue("g-new-1", "Khach.Moi@gmail.com", name: "Khách Mới")));
        Assert.Equal("Created", first.GetProperty("status").GetString());
        var auth = first.GetProperty("auth");
        Assert.False(string.IsNullOrEmpty(auth.GetProperty("token").GetString()));
        Assert.Equal("khach.moi@gmail.com", auth.GetProperty("userName").GetString());
        Assert.Equal("Khách Mới", auth.GetProperty("fullName").GetString());
        Assert.Equal(new[] { "Customer" }, auth.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ToArray());
        Assert.False(auth.GetProperty("hasPassword").GetBoolean());
        Assert.Equal("Google", Assert.Single(auth.GetProperty("externalLogins").EnumerateArray().ToList()).GetString());

        // Tài khoản mới phải tới được Core (sự kiện UserAccountChanged qua outbox).
        var harness = _factory.Services.GetTestHarness();
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!harness.Published.Select<UserAccountChanged>().Any(m => m.Context.Message.Email == "Khach.Moi@gmail.com"
                                                                       && m.Context.Message.Role == "Customer"))
        {
            Assert.True(DateTime.UtcNow < deadline, "Không thấy sự kiện UserAccountChanged của tài khoản Google mới");
            await Task.Delay(50);
        }

        // Lần sau: cùng mã Google (dù token khác) → đăng nhập vào đúng tài khoản đó, không tạo thêm.
        var again = await DataAsync(await GoogleAsync(Google.Issue("g-new-1", "Khach.Moi@gmail.com")));
        Assert.Equal("SignedIn", again.GetProperty("status").GetString());
        Assert.Equal("khach.moi@gmail.com", again.GetProperty("auth").GetProperty("userName").GetString());

        // Chưa có mật khẩu → không đăng nhập được bằng mật khẩu đoán bừa.
        Assert.Equal(HttpStatusCode.BadRequest, (await LoginAsync("khach.moi@gmail.com", "Test@1234")).StatusCode);
    }

    [Fact]
    public async Task ExistingPasswordAccount_RequiresPasswordToLink()
    {
        await RegisterAsync("glink", "glink@ichie.test", "Test@1234");
        var token = Google.Issue("g-link-1", "GLink@ichie.test");

        // Không tự liên kết theo email — hỏi mật khẩu.
        var pending = await DataAsync(await GoogleAsync(token));
        Assert.Equal("LinkRequired", pending.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, pending.GetProperty("auth").ValueKind);
        Assert.Equal("GLink@ichie.test", pending.GetProperty("email").GetString());

        Assert.Contains("Mật khẩu chưa đúng", await ErrorAsync(await GoogleAsync(token, "Sai@1234")));

        var linked = await DataAsync(await GoogleAsync(token, "Test@1234"));
        Assert.Equal("Linked", linked.GetProperty("status").GetString());
        Assert.Equal("glink", linked.GetProperty("auth").GetProperty("userName").GetString());
        Assert.True(linked.GetProperty("auth").GetProperty("hasPassword").GetBoolean());

        // Từ giờ bấm Google là vào thẳng; mật khẩu cũ vẫn dùng được.
        var signedIn = await DataAsync(await GoogleAsync(Google.Issue("g-link-1", "glink@ichie.test")));
        Assert.Equal("SignedIn", signedIn.GetProperty("status").GetString());
        Assert.True((await LoginAsync("glink", "Test@1234")).IsSuccessStatusCode);

        // Một tài khoản Google khác cùng email không chiếm được liên kết.
        Assert.Contains("tài khoản Google khác", await ErrorAsync(await GoogleAsync(Google.Issue("g-link-2", "glink@ichie.test"), "Test@1234")));
    }

    [Fact]
    public async Task StaffAndLockedAccounts_AreRefused()
    {
        // admin@ichie.vn (seed) là quản trị → không đăng nhập bằng Google, kể cả biết mật khẩu.
        Assert.Contains("quản trị", await ErrorAsync(await GoogleAsync(Google.Issue("g-admin", "admin@ichie.vn"), "Admin@123")));

        // Khách đã liên kết Google rồi bị khóa → bị chặn.
        await DataAsync(await GoogleAsync(Google.Issue("g-lock", "khoa.google@gmail.com")));
        var adminLogin = await DataAsync(await LoginAsync("admin", "Admin@123"));
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", adminLogin.GetProperty("token").GetString());
        var users = await DataAsync(await _client.GetAsync("/api/users?search=khoa.google"));
        var id = users.GetProperty("items").EnumerateArray().Single().GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/users/{id}",
            new { fullName = "Khóa Google", role = "Customer", status = "Locked" })).StatusCode);

        Assert.Contains("đã bị kho", await ErrorAsync(await GoogleAsync(Google.Issue("g-lock", "khoa.google@gmail.com"))));
    }

    [Fact]
    public async Task InvalidUnverifiedOrDisabled_AreRejected()
    {
        Assert.Contains("không hợp lệ", await ErrorAsync(await GoogleAsync("token-gia-mao")));
        Assert.Contains("chưa được Google xác minh",
            await ErrorAsync(await GoogleAsync(Google.Issue("g-unverified", "chua.xac.minh@gmail.com", emailVerified: false))));

        var token = Google.Issue("g-off", "tat.google@gmail.com");
        Google.Enabled = false;
        try
        {
            Assert.Contains("chưa được bật", await ErrorAsync(await GoogleAsync(token)));
        }
        finally
        {
            Google.Enabled = true;
        }
    }

    [Fact]
    public async Task GoogleAccount_CanSetFirstPassword_ThenChangeNeedsCurrent()
    {
        var created = await DataAsync(await GoogleAsync(Google.Issue("g-pass", "dat.matkhau@gmail.com")));
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", created.GetProperty("auth").GetProperty("token").GetString());

        // Chưa có mật khẩu → đặt luôn, không cần mật khẩu hiện tại; trả token mới (security stamp đổi).
        var set = await DataAsync(await _client.PostAsJsonAsync("/api/auth/change-password", new { newPassword = "Moi@12345" }));
        Assert.True(set.GetProperty("hasPassword").GetBoolean());
        Assert.True((await LoginAsync("dat.matkhau@gmail.com", "Moi@12345")).IsSuccessStatusCode);

        // Đã có mật khẩu → đổi phải nhập mật khẩu hiện tại.
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", set.GetProperty("token").GetString());
        Assert.Contains("mật khẩu hiện tại",
            await ErrorAsync(await _client.PostAsJsonAsync("/api/auth/change-password", new { newPassword = "Khac@12345" })));
    }
}
