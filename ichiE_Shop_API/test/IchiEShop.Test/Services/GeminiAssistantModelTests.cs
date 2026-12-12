using System.Net;
using System.Text;
using System.Text.Json;
using IchiEShop.Application.Common;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Services.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IchiEShop.Test.Services;

/// <summary>Lời gọi Gemini (Interactions API) với máy chủ giả: đúng dạng yêu cầu, đọc đúng kết quả, hết lượt thì đổi mô hình.</summary>
public class GeminiAssistantModelTests
{
    private const string Good = """{"reply":"Có Epyon nhé.","productIds":[6,5],"contactShop":true}""";

    private sealed class FakeApi(params Func<HttpResponseMessage>[] replies) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, JsonElement Body)> Seen { get; } = [];
        public IEnumerable<string?> Models => Seen.Select(s => s.Body.GetProperty("model").GetString());

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Seen.Add((request, JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct)).RootElement));
            return replies[Math.Min(Seen.Count, replies.Length) - 1]();
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode status, object body) =>
        new(status) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Answer(string text, string status = "completed") => Json(HttpStatusCode.OK, new
    {
        id = "v1_x", status, model = "gemini-3.5-flash-lite", @object = "interaction",
        steps = new object[]
        {
            new { type = "thought", signature = "abc", summary = new[] { new { type = "text", text = "đừng hiện đoạn này" } } },
            new { type = "model_output", content = new[] { new { type = "text", text } } }
        },
        usage = new { total_input_tokens = 4000, total_thought_tokens = 20, total_output_tokens = 60, total_tokens = 4080 }
    });

    private static HttpResponseMessage Error(int status, object code) => Json((HttpStatusCode)status, new { error = new { code, message = "x" } });

    private static (GeminiAssistantModel Model, FakeApi Api) Setup(params Func<HttpResponseMessage>[] replies)
    {
        var api = new FakeApi(replies);
        var options = new AssistantOptions { ApiKey = " khoa-thu\n", Model = "gemini-a, gemini-b" };
        return (new GeminiAssistantModel(new HttpClient(api), Options.Create(options), NullLogger<GeminiAssistantModel>.Instance), api);
    }

    private static Task<AssistantModelAnswer> Ask(GeminiAssistantModel m, params AssistantModelTurn[] history) =>
        m.AskAsync("Hướng dẫn", history, "Còn cái nào rẻ hơn?", CancellationToken.None);

    [Fact]
    public async Task SendsExpectedRequest_AndReadsOnlyTheAnswerStep()
    {
        var (model, api) = Setup(() => Answer(Good));
        var answer = await Ask(model, new AssistantModelTurn("Gundam nào đẹp?", new("Wing Zero đẹp.", [5], false)));

        Assert.Equal(("Có Epyon nhé.", true), (answer.Reply, answer.ContactShop));
        Assert.Equal(new[] { 6, 5 }, answer.ProductIds);

        var (request, body) = Assert.Single(api.Seen);
        Assert.Equal("https://generativelanguage.googleapis.com/v1beta/interactions", request.RequestUri!.ToString());   // khóa không nằm trên địa chỉ
        Assert.Equal("khoa-thu", request.Headers.GetValues("x-goog-api-key").Single());
        Assert.Equal("gemini-a", body.GetProperty("model").GetString());
        Assert.False(body.GetProperty("store").GetBoolean());
        Assert.Equal("Hướng dẫn", body.GetProperty("system_instruction").GetString());
        Assert.Equal("low", body.GetProperty("generation_config").GetProperty("thinking_level").GetString());
        Assert.Equal("application/json", body.GetProperty("response_format").GetProperty("mime_type").GetString());
        Assert.Equal("object", body.GetProperty("response_format").GetProperty("schema").GetProperty("type").GetString());
        var input = body.GetProperty("input").GetString();
        Assert.Contains("Khách: Gundam nào đẹp?", input);
        Assert.Contains("Wing Zero đẹp.", input);
        Assert.EndsWith("Câu hỏi mới của khách: Còn cái nào rẻ hơn?", input);
    }

    [Fact]
    public async Task FirstQuestion_IsSentAsIs()
    {
        var (model, api) = Setup(() => Answer(Good));
        await Ask(model);
        Assert.Equal("Còn cái nào rẻ hơn?", Assert.Single(api.Seen).Body.GetProperty("input").GetString());
    }

    public static TheoryData<int, string> WorthTryingAnotherModel => new()
        { { 429, "quota_exceeded" }, { 429, "rate_limit_exceeded" }, { 404, "model_not_found" }, { 503, "service_unavailable" }, { 500, "api_error" } };

    [Theory]
    [MemberData(nameof(WorthTryingAnotherModel))]
    public async Task FirstModelUnavailable_SecondModelAnswers(int status, string code)
    {
        var (model, api) = Setup(() => Error(status, code), () => Answer(Good));
        Assert.Equal("Có Epyon nhé.", (await Ask(model)).Reply);
        Assert.Equal(new[] { "gemini-a", "gemini-b" }, api.Models);
    }

    [Fact]
    public async Task BothModelsOutOfDailyQuota_IsReportedAsExhausted()
    {
        var (model, _) = Setup(() => Error(429, "quota_exceeded"),
            () => Json(HttpStatusCode.TooManyRequests, new { error = new { code = 429, status = "RESOURCE_EXHAUSTED", message = "x",
                details = new[] { new { quotaId = "GenerateRequestsPerDayPerProjectPerModel-FreeTier" } } } }));   // kiểu lỗi cũ của Google
        Assert.True((await Assert.ThrowsAsync<AssistantModelException>(() => Ask(model))).QuotaExhausted);

        var (busy, _) = Setup(() => Error(429, "quota_exceeded"), () => Error(429, "rate_limit_exceeded"));
        Assert.False((await Assert.ThrowsAsync<AssistantModelException>(() => Ask(busy))).QuotaExhausted);   // phút sau hỏi lại được
    }

    [Theory]
    [InlineData(400, "invalid_request")]
    [InlineData(401, "authentication")]
    [InlineData(403, "permission_denied")]
    public async Task WrongKeyOrRequest_IsNotRetried(int status, string code)
    {
        var (model, api) = Setup(() => Error(status, code));
        await Assert.ThrowsAsync<AssistantModelException>(() => Ask(model));
        Assert.Single(api.Seen);
    }

    /// <summary>Đúng mẫu Google trả khi sai khóa (chép lại từ lần gọi thật 13/12/2026): mảng, mã số, HTTP 400.</summary>
    [Fact]
    public async Task InvalidKey_InGooglesRealErrorShape_IsNotRetried()
    {
        var (model, api) = Setup(() => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("""
                [{ "error": { "code": 400, "message": "API key not valid. Please pass a valid API key.", "status": "INVALID_ARGUMENT",
                   "details": [ { "@type": "type.googleapis.com/google.rpc.ErrorInfo", "reason": "API_KEY_INVALID", "domain": "googleapis.com" } ] } }]
                """)
        });
        Assert.Contains("Khóa", (await Assert.ThrowsAsync<AssistantModelException>(() => Ask(model))).Message);
        Assert.Single(api.Seen);
    }

    [Fact]
    public async Task BlockedBySafetyFilter_BecomesAPoliteAnswer()
    {
        var (asError, _) = Setup(() => Error(400, "safety"));
        Assert.Contains("không trả lời được", (await Ask(asError)).Reply);

        var (in200, _) = Setup(() => Json(HttpStatusCode.OK, new { status = "failed", errors = new[] { new { code = "prohibited_content", message = "x" } } }));
        Assert.Contains("không trả lời được", (await Ask(in200)).Reply);
    }

    [Fact]
    public async Task UnreadableAnswerOrNetworkError_FailsAfterBothModels()
    {
        var (cut, cutApi) = Setup(() => Answer("""{"reply":"Đang nói dở""", "incomplete"), () => Json(HttpStatusCode.OK, new { status = "completed" }));
        Assert.False((await Assert.ThrowsAsync<AssistantModelException>(() => Ask(cut))).QuotaExhausted);
        Assert.Equal(2, cutApi.Seen.Count);

        var (offline, _) = Setup(() => throw new HttpRequestException("mất mạng"));
        await Assert.ThrowsAsync<AssistantModelException>(() => Ask(offline));

        var (html, _) = Setup(() => new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>") });
        await Assert.ThrowsAsync<AssistantModelException>(() => Ask(html));
    }
}
