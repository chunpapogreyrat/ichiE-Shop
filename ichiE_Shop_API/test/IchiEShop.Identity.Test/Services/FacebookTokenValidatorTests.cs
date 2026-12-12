using System.Net;
using System.Text;
using IchiEShop.Identity.Infrastructure.Security;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IchiEShop.Identity.Test.Services;

/// <summary>
/// Bộ kiểm access token Facebook thật (<see cref="FacebookTokenValidator"/>) với một "Graph API giả" (HttpMessageHandler
/// trả JSON dựng sẵn): token phải thuộc đúng App ID của shop, đọc mã/tên/email, Facebook từ chối token → null, Facebook
/// lỗi / mất mạng → báo khách thử lại, có App Secret thì kèm appsecret_proof.
/// </summary>
public class FacebookTokenValidatorTests
{
    private const string AppId = "1234567890";

    /// <summary>Graph API giả: trả lời theo đường dẫn (<c>app</c>, <c>me</c>) và ghi lại các yêu cầu đã nhận.</summary>
    private sealed class FakeGraph : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = new();
        public Func<string, (HttpStatusCode Status, string Body)> Reply { get; set; } = _ => (HttpStatusCode.OK, "{}");

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request.RequestUri!);
            var path = request.RequestUri!.AbsolutePath.Split('/').Last();   // "/v26.0/me" → "me"
            var (status, body) = Reply(path);
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }

    private static (FacebookTokenValidator Validator, FakeGraph Graph) Create(string appId = AppId, string appSecret = "")
    {
        var graph = new FakeGraph();
        var validator = new FacebookTokenValidator(new HttpClient(graph),
            Options.Create(new FacebookAuthOptions { AppId = appId, AppSecret = appSecret, GraphApiVersion = "v26.0" }),
            NullLogger<FacebookTokenValidator>.Instance);
        return (validator, graph);
    }

    private static (HttpStatusCode, string) Ok(string json) => (HttpStatusCode.OK, json);

    [Fact]
    public async Task ValidToken_ForShopApp_ReturnsIdentity()
    {
        var (validator, graph) = Create();
        graph.Reply = path => path == "app"
            ? Ok("""{"id":"1234567890","name":"ichiE Shop"}""")
            : Ok("""{"id":"10229998887776665","name":"Nguyễn Văn A","email":"van.a@example.com","picture":{"data":{"url":"https://scontent.xx.fbcdn.net/a.jpg","is_silhouette":false}}}""");

        var id = await validator.ValidateAsync("EAAtoken123");

        Assert.NotNull(id);
        Assert.Equal("10229998887776665", id!.Subject);
        Assert.Equal("van.a@example.com", id.Email);
        Assert.Equal("Nguyễn Văn A", id.Name);
        Assert.Equal("https://scontent.xx.fbcdn.net/a.jpg", id.PictureUrl);

        // Hỏi /app trước rồi /me, đúng phiên bản, đúng trường; không có App Secret thì không gửi appsecret_proof.
        Assert.Equal(2, graph.Requests.Count);
        Assert.Equal("graph.facebook.com", graph.Requests[0].Host);
        Assert.Equal("/v26.0/app", graph.Requests[0].AbsolutePath);
        Assert.Equal("/v26.0/me", graph.Requests[1].AbsolutePath);
        Assert.Contains("fields=id%2Cname%2Cemail", graph.Requests[1].Query);
        Assert.All(graph.Requests, u => Assert.Contains("access_token=EAAtoken123", u.Query));
        Assert.All(graph.Requests, u => Assert.DoesNotContain("appsecret_proof", u.Query));
    }

    /// <summary>Hình người mặc định của Facebook không phải ảnh của khách → bỏ qua, shop hiện chữ cái đầu.</summary>
    [Fact]
    public async Task DefaultSilhouette_IsNotUsedAsPicture()
    {
        var (validator, graph) = Create();
        graph.Reply = path => path == "app"
            ? Ok("""{"id":"1234567890"}""")
            : Ok("""{"id":"1","email":"a@example.com","picture":{"data":{"url":"https://scontent.xx.fbcdn.net/x.jpg","is_silhouette":true}}}""");

        Assert.Null((await validator.ValidateAsync("EAAtoken"))!.PictureUrl);
    }

    [Fact]
    public async Task TokenOfAnotherApp_IsRejected_WithoutReadingProfile()
    {
        var (validator, graph) = Create();
        graph.Reply = path => path == "app"
            ? Ok("""{"id":"999999","name":"Ứng dụng khác"}""")
            : Ok("""{"id":"1","email":"nan.nhan@example.com"}""");

        Assert.Null(await validator.ValidateAsync("EAAtoken-cua-app-khac"));
        Assert.Single(graph.Requests);   // không hỏi tiếp /me
    }

    [Theory]
    [InlineData("declined", false)]
    [InlineData("granted", true)]
    [InlineData(null, false)]   // chưa từng xin quyền email
    public async Task NoEmail_ReadsEmailPermissionStatus(string? status, bool granted)
    {
        var (validator, graph) = Create();
        var permissions = status is null
            ? """{"data":[{"permission":"public_profile","status":"granted"}]}"""
            : $$"""{"data":[{"permission":"public_profile","status":"granted"},{"permission":"email","status":"{{status}}"}]}""";
        graph.Reply = path => path switch
        {
            "app" => Ok("""{"id":"1234567890"}"""),
            "permissions" => Ok(permissions),
            _ => Ok("""{"id":"555","name":"Chỉ Có SĐT"}""")
        };

        var id = await validator.ValidateAsync("EAAtoken");
        Assert.NotNull(id);
        Assert.Null(id!.Email);
        Assert.Equal("555", id.Subject);
        Assert.Equal(granted, id.EmailGranted);
        Assert.Equal("/v26.0/me/permissions", graph.Requests[2].AbsolutePath);
    }

    [Fact]
    public async Task FacebookRejectsToken_ReturnsNull()
    {
        var (validator, graph) = Create();
        graph.Reply = _ => (HttpStatusCode.BadRequest,
            """{"error":{"message":"Error validating access token","type":"OAuthException","code":190}}""");

        Assert.Null(await validator.ValidateAsync("EAAhet-han"));
    }

    [Fact]
    public async Task FacebookDown_AsksToRetryLater()
    {
        var (validator, graph) = Create();
        graph.Reply = _ => (HttpStatusCode.InternalServerError, "{}");

        var ex = await Assert.ThrowsAsync<BusinessException>(() => validator.ValidateAsync("EAAtoken"));
        Assert.Contains("Chưa kết nối được tới Facebook", ex.Message);
    }

    [Fact]
    public async Task NotConfiguredOrBlankToken_ReturnsNullWithoutCallingFacebook()
    {
        var (off, offGraph) = Create(appId: "");
        Assert.False(off.Enabled);
        Assert.Null(await off.ValidateAsync("EAAtoken"));
        Assert.Empty(offGraph.Requests);

        var (on, onGraph) = Create();
        Assert.True(on.Enabled);
        Assert.Null(await on.ValidateAsync("   "));
        Assert.Empty(onGraph.Requests);
    }

    [Fact]
    public async Task WithAppSecret_SendsAppSecretProof()
    {
        // Vector chuẩn HMAC-SHA256 (khóa "key", thông điệp "The quick brown fox jumps over the lazy dog").
        Assert.Equal("f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8",
            FacebookTokenValidator.AppSecretProof("The quick brown fox jumps over the lazy dog", "key"));

        var (validator, graph) = Create(appSecret: "bi-mat-ung-dung");
        graph.Reply = path => path == "app" ? Ok("""{"id":"1234567890"}""") : Ok("""{"id":"7","email":"a@example.com"}""");

        Assert.NotNull(await validator.ValidateAsync("EAAtoken"));
        var proof = FacebookTokenValidator.AppSecretProof("EAAtoken", "bi-mat-ung-dung");
        Assert.All(graph.Requests, u => Assert.Contains("appsecret_proof=" + proof, u.Query));
    }
}
