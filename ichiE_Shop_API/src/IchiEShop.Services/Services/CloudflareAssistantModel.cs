using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using IchiEShop.Application.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

/// <summary>
/// Gọi Workers AI của Cloudflare (REST, kiểu chat completions) — miễn phí 10.000 đơn vị/ngày, không cần thẻ và nhận cả máy chủ
/// đặt ở Hồng Kông, nơi Google không phục vụ Gemini. Hạn mức ngày tính CHUNG cho cả tài khoản nên hết lượt thì không thử mô hình
/// khác. Nhật ký chỉ ghi số token và mã lỗi, KHÔNG ghi câu hỏi của khách hay khóa API.
/// </summary>
public class CloudflareAssistantModel : IAssistantModel
{
    private const int MaxTokens = 1000;

    /// <summary>Mã lỗi Cloudflare khi dùng hết phần miễn phí trong ngày.</summary>
    private const int DailyAllocationUsed = 3036;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly object AnswerFormat = new
    {
        type = "json_schema",
        json_schema = new
        {
            name = "answer",
            strict = true,
            schema = new
            {
                type = "object",
                properties = new
                {
                    reply = new { type = "string", description = "Câu trả lời cho khách, chữ thường không markdown." },
                    productIds = new
                    {
                        type = "array", items = new { type = "integer" }, maxItems = 3,
                        description = "Id sản phẩm gợi ý, tối đa 3, món hợp nhất trước. Rỗng nếu câu hỏi không cần gợi ý."
                    },
                    contactShop = new { type = "boolean", description = "true khi khách cần người thật của shop." }
                },
                required = new[] { "reply", "productIds", "contactShop" },
                additionalProperties = false
            }
        }
    };

    private readonly HttpClient _http;
    private readonly AssistantOptions _options;
    private readonly ILogger<CloudflareAssistantModel> _logger;

    public CloudflareAssistantModel(HttpClient http, IOptions<AssistantOptions> options, ILogger<CloudflareAssistantModel> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<AssistantModelAnswer> AskAsync(string instructions, IReadOnlyList<AssistantModelTurn> history, string question, CancellationToken ct)
    {
        var messages = new List<object> { new { role = "system", content = instructions } };
        foreach (var turn in history)
        {
            messages.Add(new { role = "user", content = turn.Question });
            messages.Add(new { role = "assistant", content = JsonSerializer.Serialize(turn.Answer, Json) });
        }
        messages.Add(new { role = "user", content = question });

        foreach (var model in _options.ModelIds)
            if (await TryAskAsync(model, messages, ct) is { } answer) return answer;
        throw new AssistantModelException("Cloudflare không trả lời được.");
    }

    /// <summary>null = lỗi tạm thời, thử mô hình kế tiếp. Lỗi mà đổi mô hình cũng không hết (sai khóa, hết phần miễn phí) thì ném ngay.</summary>
    private async Task<AssistantModelAnswer?> TryAskAsync(string model, List<object> messages, CancellationToken ct)
    {
        var account = Uri.EscapeDataString(_options.CloudflareAccountId.Trim());
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.CloudflareApiBase.TrimEnd('/')}/accounts/{account}/ai/v1/chat/completions")
        {
            Content = JsonContent.Create(new
            {
                model, messages,
                max_tokens = MaxTokens,
                temperature = 0.3,
                response_format = AnswerFormat,
                // Để mô hình tự suy nghĩ thì mỗi câu mất 15–30 giây; tắt đi còn 2–5 giây mà vẫn chọn đúng món (đo 13/12/2026).
                chat_template_kwargs = new { enable_thinking = false }
            }, options: Json)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey.Trim());

        HttpStatusCode status;
        string raw;
        try
        {
            using var response = await _http.SendAsync(request, ct);
            status = response.StatusCode;
            raw = await response.Content.ReadAsStringAsync(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            _logger.LogWarning("Không gọi được Cloudflare ({Model}): {Type}", model, ex.GetType().Name);
            return null;
        }

        using var doc = TryParse(raw);
        var root = doc?.RootElement ?? default;

        if ((int)status is < 200 or > 299)
        {
            var code = Number(First(root, "errors"), "code");
            if (code == DailyAllocationUsed)
            {
                _logger.LogWarning("Cloudflare đã hết phần miễn phí hôm nay.");
                throw new AssistantModelException("Cloudflare đã hết phần miễn phí hôm nay.") { QuotaExhausted = true };
            }
            if (status == HttpStatusCode.Unauthorized)
            {
                _logger.LogError("Cloudflare từ chối khóa (401 {Code}) — kiểm tra ASSISTANT_API_KEY và ASSISTANT_CLOUDFLARE_ACCOUNT_ID trong .env.", code);
                throw new AssistantModelException("Khóa Cloudflare không dùng được.");
            }
            // 403 mô hình chỉ dành cho gói trả phí, 410 mô hình bị gỡ, 429 hết chỗ, 5xx quá tải.
            _logger.LogWarning("Cloudflare ({Model}) trả lỗi {Status} {Code}", model, (int)status, code);
            return null;
        }

        var usage = Property(root, "usage");
        _logger.LogInformation("Trợ lý AI ({Model}): vào {Input}, ra {Output} token", model,
            Number(usage, "prompt_tokens"), Number(usage, "completion_tokens"));

        var choice = First(root, "choices");
        if (Parse(Property(Property(choice, "message"), "content")) is { } answer) return answer;
        var reason = Property(choice, "finish_reason");
        _logger.LogWarning("Câu trả lời của Cloudflare ({Model}) không đọc được (kết thúc {Reason})", model,
            reason.ValueKind == JsonValueKind.String ? reason.GetString() : null);
        return null;
    }

    private static JsonDocument? TryParse(string raw)
    {
        try { return JsonDocument.Parse(raw); }
        catch (JsonException) { return null; }
    }

    private static JsonElement Property(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var value) ? value : default;

    private static JsonElement First(JsonElement e, string name) =>
        Property(e, name) is { ValueKind: JsonValueKind.Array } list && list.GetArrayLength() > 0 ? list[0] : default;

    private static long Number(JsonElement e, string name) =>
        Property(e, name) is { ValueKind: JsonValueKind.Number } v && v.TryGetInt64(out var n) ? n : 0;

    /// <summary>Có mô hình trả nội dung là chuỗi JSON, có mô hình trả thẳng đối tượng.</summary>
    private static AssistantModelAnswer? Parse(JsonElement content)
    {
        try
        {
            var answer = content.ValueKind switch
            {
                JsonValueKind.String => JsonSerializer.Deserialize<AssistantModelAnswer>(content.GetString()!, Json),
                JsonValueKind.Object => content.Deserialize<AssistantModelAnswer>(Json),
                _ => null
            };
            return string.IsNullOrWhiteSpace(answer?.Reply) ? null : answer with { ProductIds = answer.ProductIds ?? [] };
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
