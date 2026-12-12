using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using IchiEShop.Identity.Test.TestSupport;

namespace IchiEShop.Identity.Test.Integration;

/// <summary>Ảnh đại diện: tự lấy từ Google/Facebook khi chưa có ảnh, khách đổi / xóa, và ảnh đã xóa không tự quay lại.</summary>
[Collection("Identity")]
public class AvatarTests : IClassFixture<IdentityTestFactory>
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4, 5, 6, 7, 8];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];

    private readonly IdentityTestFactory _factory;
    private readonly HttpClient _client;

    public AvatarTests(IdentityTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private string Picture(string name, byte[] content)
    {
        var url = "https://lh3.googleusercontent.com/" + name;
        _factory.Pictures.Pictures[url] = content;
        return url;
    }

    /// <returns>URL ảnh trong kết quả đăng nhập; client giữ token để gọi tiếp.</returns>
    private async Task<string?> SignInAsync(string provider, object body)
    {
        _client.DefaultRequestHeaders.Authorization = null;
        var auth = (await DataAsync(await _client.PostAsJsonAsync("/api/auth/" + provider, body))).GetProperty("auth");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("token").GetString());
        return Avatar(auth);
    }

    private Task<string?> GoogleAsync(string subject, string? picture) =>
        SignInAsync("google", new { idToken = _factory.Google.Issue(subject, subject + "@gmail.com", picture: picture) });

    private static string? Avatar(JsonElement e) => e.GetProperty("avatar").GetString();

    private static async Task<JsonElement> DataAsync(HttpResponseMessage resp)
    {
        var body = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, body);
        return JsonDocument.Parse(body).RootElement.GetProperty("data");
    }

    private Task<HttpResponseMessage> UploadAsync(byte[] content)
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return _client.PutAsync("/api/auth/me/avatar", new MultipartFormDataContent { { file, "file", "a.jpg" } });
    }

    [Fact]
    public async Task FirstGoogleLogin_StoresPictureAtShop()
    {
        var url = await GoogleAsync("av-new", Picture("new", Jpeg));
        Assert.StartsWith("http://localhost:5100/uploads/avatars/", url);
        Assert.EndsWith(".jpg", url);
        Assert.Equal(Jpeg, _factory.Avatars.Files[url!]);
        Assert.Equal(url, Avatar(await DataAsync(await _client.GetAsync("/api/auth/me"))));
    }

    /// <summary>Tài khoản tạo trước khi có tính năng này: đăng nhập lại là có ảnh. Đã có ảnh thì lần sau không đổi theo Google.</summary>
    [Fact]
    public async Task ExistingAccountWithoutPicture_GetsItOnNextLogin_ThenKeepsIt()
    {
        Assert.Null(await GoogleAsync("av-old", null));
        var url = await GoogleAsync("av-old", Picture("old-1", Jpeg));
        Assert.NotNull(url);
        Assert.Equal(url, await GoogleAsync("av-old", Picture("old-2", Png)));
    }

    [Fact]
    public async Task FacebookLogin_StoresPicture()
    {
        var token = _factory.Facebook.Issue("av-fb", "av-fb@example.com", picture: Picture("fb", Png));
        Assert.EndsWith(".png", await SignInAsync("facebook", new { accessToken = token }));
    }

    [Fact]
    public async Task PictureFailure_DoesNotBlockLogin()
    {
        Assert.Null(await GoogleAsync("av-broken", FakeAvatarDownloader.Broken));
        Assert.Null(await GoogleAsync("av-broken", Picture("html", "<html>không phải ảnh</html>"u8.ToArray())));
        Assert.NotNull(await GoogleAsync("av-broken", Picture("ok", Jpeg)));   // lần sau tải được thì vẫn lấy
    }

    [Fact]
    public async Task Change_ReplacesPicture_AndDeletesOldFile()
    {
        var old = await GoogleAsync("av-change", Picture("change", Jpeg));
        var url = Avatar(await DataAsync(await UploadAsync(Png)));
        Assert.EndsWith(".png", url);   // theo nội dung, không theo Content-Type/tên file khai báo
        Assert.False(_factory.Avatars.Files.ContainsKey(old!));
        Assert.Equal(Png, _factory.Avatars.Files[url!]);
        Assert.Equal(url, await GoogleAsync("av-change", Picture("change-2", Jpeg)));
    }

    [Fact]
    public async Task Remove_DeletesFile_AndNextLoginDoesNotBringItBack()
    {
        var url = await GoogleAsync("av-remove", Picture("remove", Jpeg));
        Assert.Null(Avatar(await DataAsync(await _client.DeleteAsync("/api/auth/me/avatar"))));
        Assert.False(_factory.Avatars.Files.ContainsKey(url!));
        Assert.Null(await GoogleAsync("av-remove", Picture("remove", Jpeg)));
        Assert.NotNull(Avatar(await DataAsync(await UploadAsync(Jpeg))));   // tự thêm lại thì được
    }

    [Fact]
    public async Task InvalidUpload_IsRejected_AndKeepsCurrentPicture()
    {
        var url = await GoogleAsync("av-invalid", Picture("invalid", Jpeg));
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync("<svg onload=alert(1)>"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync([])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync([.. Jpeg, .. new byte[2 * 1024 * 1024]])).StatusCode);
        Assert.Equal(url, Avatar(await DataAsync(await _client.GetAsync("/api/auth/me"))));
        Assert.True(_factory.Avatars.Files.ContainsKey(url!));
    }

    [Fact]
    public async Task ChangeAndRemove_RequireSignIn()
    {
        _client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await UploadAsync(Jpeg)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.DeleteAsync("/api/auth/me/avatar")).StatusCode);
    }
}
