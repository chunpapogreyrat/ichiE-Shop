using System.Net;
using System.Text;
using System.Text.Json;
using IchiEShop.Application.Common;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Services.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IchiEShop.Test.Services;

/// <summary>Lời gọi Workers AI của Cloudflare với máy chủ giả: đúng dạng yêu cầu, đọc đúng kết quả và các mã lỗi.</summary>
public class CloudflareAssistantModelTests
{
    private const string Good = """{"reply":"Có Epyon nhé.","productIds":[6,5],"contactShop":true}""";

    private sealed class FakeApi(params Func<HttpResponseMessage>[] replies) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, JsonElement Body)> Seen { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Seen.Add((request, JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct)).RootElement));
            return replies[Math.Min(Seen.Count, replies.Length) - 1]();
        }
    }

    private static HttpResponseMessage Json(int status, object body) =>
        new((HttpStatusCode)status) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Answer(object? content, string finish = "stop") => Json(200, new
    {
        choices = new[] { new { index = 0, finish_reason = finish, message = new { role = "assistant", content } } },
        usage = new { prompt_tokens = 3400, completion_tokens = 80 }
    });

    private static HttpResponseMessage Error(int status, int code) =>
        Json(status, new { success = false, errors = new[] { new { code, message = "x" } }, result = new { } });

    private static (CloudflareAssistantModel Model, FakeApi Api) Setup(params Func<HttpResponseMessage>[] replies)
    {
        var api = new FakeApi(replies);
        var options = new AssistantOptions { ApiKey = " khoa-thu\n", Model = "@cf/a/mot, @cf/b/hai", CloudflareAccountId = " tai-khoan " };
        return (new CloudflareAssistantModel(new HttpClient(api), Options.Create(options), NullLogger<CloudflareAssistantModel>.Instance), api);
    }

    private static Task<AssistantModelAnswer> Ask(CloudflareAssistantModel m, params AssistantModelTurn[] history) =>
        m.AskAsync("Hướng dẫn", history, "Còn cái nào rẻ hơn?", CancellationToken.None);

    [Fact]
    public async Task SendsExpectedRequest_AndReadsTheAnswer()
    {
        var (model, api) = Setup(() => Answer(Good));
        var answer = await Ask(model, new AssistantModelTurn("Gundam nào đẹp?", new("Wing Zero đẹp.", [5], false)));

        Assert.Equal(("Có Epyon nhé.", true), (answer.Reply, answer.ContactShop));
        Assert.Equal(new[] { 6, 5 }, answer.ProductIds);

        var (request, body) = Assert.Single(api.Seen);
        Assert.Equal("https://api.cloudflare.com/client/v4/accounts/tai-khoan/ai/v1/chat/completions", request.RequestUri!.ToString());
        Assert.Equal("Bearer khoa-thu", request.Headers.Authorization!.ToString());
        Assert.Equal("@cf/a/mot", body.GetProperty("model").GetString());
        Assert.False(body.GetProperty("chat_template_kwargs").GetProperty("enable_thinking").GetBoolean());
        Assert.Equal("json_schema", body.GetProperty("response_format").GetProperty("type").GetString());

        var messages = body.GetProperty("messages").EnumerateArray().Select(m => (m.GetProperty("role").GetString(), m.GetProperty("content").GetString())).ToList();
        Assert.Equal(new[] { "system", "user", "assistant", "user" }, messages.Select(m => m.Item1));
        Assert.Equal("Hướng dẫn", messages[0].Item2);
        Assert.Contains("Wing Zero đẹp.", messages[2].Item2);
        Assert.Equal("Còn cái nào rẻ hơn?", messages[3].Item2);
    }

    [Fact]
    public async Task AnswerAsObject_IsAlsoRead()
    {
        var (model, _) = Setup(() => Answer(new { reply = "Chào bạn.", productIds = (int[]?)null, contactShop = false }));
        var answer = await Ask(model);
        Assert.Equal("Chào bạn.", answer.Reply);
        Assert.Empty(answer.ProductIds);
    }

    [Theory]
    [InlineData(403, 5035)]   // mô hình chỉ dành cho gói trả phí
    [InlineData(410, 5028)]   // mô hình bị gỡ (gặp thật 13/12/2026)
    [InlineData(429, 3040)]   // hết chỗ tạm thời
    [InlineData(500, 0)]
    public async Task FirstModelUnavailable_SecondModelAnswers(int status, int code)
    {
        var (model, api) = Setup(() => Error(status, code), () => Answer(Good));
        Assert.Equal("Có Epyon nhé.", (await Ask(model)).Reply);
        Assert.Equal(new[] { "@cf/a/mot", "@cf/b/hai" }, api.Seen.Select(s => s.Body.GetProperty("model").GetString()));
    }

    [Theory]
    [InlineData(429, 3036, true)]     // hết phần miễn phí trong ngày: tính chung cả tài khoản
    [InlineData(401, 10000, false)]   // sai khóa
    public async Task AccountWideErrors_AreNotRetried(int status, int code, bool exhausted)
    {
        var (model, api) = Setup(() => Error(status, code));
        Assert.Equal(exhausted, (await Assert.ThrowsAsync<AssistantModelException>(() => Ask(model))).QuotaExhausted);
        Assert.Single(api.Seen);
    }

    [Fact]
    public async Task UnreadableAnswerOrNetworkError_FailsAfterBothModels()
    {
        var (cut, cutApi) = Setup(() => Answer("""{"reply":"Đang nói dở""", "length"), () => Answer(null));
        Assert.False((await Assert.ThrowsAsync<AssistantModelException>(() => Ask(cut))).QuotaExhausted);
        Assert.Equal(2, cutApi.Seen.Count);

        var (offline, _) = Setup(() => throw new HttpRequestException("mất mạng"));
        await Assert.ThrowsAsync<AssistantModelException>(() => Ask(offline));

        var (html, _) = Setup(() => new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>") });
        await Assert.ThrowsAsync<AssistantModelException>(() => Ask(html));
    }
}
