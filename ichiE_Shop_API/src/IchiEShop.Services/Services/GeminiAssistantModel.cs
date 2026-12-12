using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using IchiEShop.Application.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

/// <summary>
/// Gọi Gemini của Google qua Interactions API (REST) — dùng được bậc miễn phí, không cần thẻ. Bậc miễn phí giới hạn số câu
/// mỗi ngày RIÊNG cho từng mô hình, nên mô hình đầu hết lượt hoặc quá tải thì thử mô hình kế tiếp trong
/// <see cref="AssistantOptions.ModelIds"/>. Nhật ký chỉ ghi số token và mã lỗi, KHÔNG ghi câu hỏi của khách hay khóa API.
/// </summary>
public class GeminiAssistantModel : IAssistantModel
{
    /// <summary>Gồm cả phần mô hình suy nghĩ trước khi trả lời; câu trả lời thật chỉ vài trăm token.</summary>
    private const int MaxTokens = 4000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Mã Google trả khi bộ lọc an toàn chặn câu hỏi hoặc câu trả lời.</summary>
    private static readonly HashSet<string> Blocked = new(StringComparer.OrdinalIgnoreCase)
        { "safety", "recitation", "language", "prohibited_content", "spii", "blocklist", "content_blocked" };

    private static readonly object AnswerFormat = new
    {
        type = "text",
        mime_type = "application/json",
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
            required = new[] { "reply", "productIds", "contactShop" }
        }
    };

    private readonly HttpClient _http;
    private readonly AssistantOptions _options;
    private readonly ILogger<GeminiAssistantModel> _logger;

    public GeminiAssistantModel(HttpClient http, IOptions<AssistantOptions> options, ILogger<GeminiAssistantModel> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<AssistantModelAnswer> AskAsync(string instructions, IReadOnlyList<AssistantModelTurn> history, string question, CancellationToken ct)
    {
        var input = BuildInput(history, question);
        var dailyQuotaOnly = true;
        foreach (var model in _options.ModelIds)
        {
            var (answer, failure) = await TryAskAsync(model, instructions, input, ct);
            if (answer != null) return answer;
            dailyQuotaOnly &= failure == Failure.DailyQuota;
        }
        throw new AssistantModelException(dailyQuotaOnly ? "Gemini đã hết lượt miễn phí hôm nay." : "Gemini không trả lời được.") { QuotaExhausted = dailyQuotaOnly };
    }

    private enum Failure { None, DailyQuota, Temporary }

    /// <summary>Hỏi một mô hình. Lỗi mà đổi mô hình cũng không hết (sai khóa, sai yêu cầu) thì ném ngay.</summary>
    private async Task<(AssistantModelAnswer? Answer, Failure Failure)> TryAskAsync(string model, string instructions, string input, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _options.GeminiApiBase.TrimEnd('/') + "/interactions")
        {
            Content = JsonContent.Create(new
            {
                model,
                store = false,   // không để Google lưu cuộc trò chuyện để tra lại
                system_instruction = instructions,
                input,
                generation_config = new { thinking_level = "low", max_output_tokens = MaxTokens },
                response_format = AnswerFormat
            }, options: Json)
        };
        request.Headers.Add("x-goog-api-key", _options.ApiKey.Trim());
        request.Headers.Add("Api-Revision", "2026-05-20");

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
            _logger.LogWarning("Không gọi được Gemini ({Model}): {Type}", model, ex.GetType().Name);
            return (null, Failure.Temporary);
        }

        using var doc = TryParse(raw);
        // Lỗi ở lớp ngoài của Google (vd sai khóa) bọc trong mảng: [{ "error": … }].
        var root = doc is null ? default : Items(doc.RootElement).DefaultIfEmpty(doc.RootElement).First();
        var code = ErrorCode(root);

        if (code != null && Blocked.Contains(code))
            return (new AssistantModelAnswer("Câu này mình không trả lời được. Bạn hỏi mình về mô hình, giá hoặc chính sách của shop nhé.", [], false), Failure.None);

        if ((int)status is < 200 or > 299)
        {
            // Google báo hết lượt ngày bằng mã quota_exceeded; kiểu lỗi cũ ghi "PerDay" trong tên hạn mức.
            if (status == HttpStatusCode.TooManyRequests)
            {
                var daily = code == "quota_exceeded" || raw.Contains("PerDay", StringComparison.OrdinalIgnoreCase);
                _logger.LogWarning("Gemini ({Model}) hết hạn mức {Kind}", model, daily ? "trong ngày" : "mỗi phút");
                return (null, daily ? Failure.DailyQuota : Failure.Temporary);
            }
            // Lỗi cấu hình: ghi lời giải thích của Google (không chứa câu hỏi) để chủ shop biết sửa gì.
            if (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.PaymentRequired || code == "API_KEY_INVALID")
            {
                _logger.LogError("Gemini từ chối khóa ({Status} {Code}): {Message} — kiểm tra ASSISTANT_API_KEY trong .env.", (int)status, code, ErrorMessage(root));
                throw new AssistantModelException("Khóa Gemini không dùng được.");
            }
            _logger.LogWarning("Gemini ({Model}) trả lỗi {Status} {Code}", model, (int)status, code);
            if (status == HttpStatusCode.BadRequest) throw new AssistantModelException("Gemini từ chối yêu cầu.");
            return (null, Failure.Temporary);   // 404 mô hình bị gỡ, 5xx quá tải
        }

        var usage = Property(root, "usage");
        _logger.LogInformation("Trợ lý AI ({Model}): vào {Input}, suy nghĩ {Thought}, ra {Output} token", model,
            Number(usage, "total_input_tokens"), Number(usage, "total_thought_tokens"), Number(usage, "total_output_tokens"));

        if (Parse(AnswerText(root)) is { } answer) return (answer, Failure.None);
        _logger.LogWarning("Câu trả lời của Gemini ({Model}) không đọc được (trạng thái {Status})", model, Text(root, "status"));
        return (null, Failure.Temporary);
    }

    /// <summary>
    /// Các câu trước gộp vào cùng một đoạn văn bản: gửi từng lượt riêng thì Google bắt gửi kèm "chữ ký suy nghĩ" của lượt cũ,
    /// mà shop không lưu nội dung trò chuyện ở máy chủ.
    /// </summary>
    private static string BuildInput(IReadOnlyList<AssistantModelTurn> history, string question)
    {
        if (history.Count == 0) return question;
        var sb = new StringBuilder("<cac_cau_truoc>\n");
        foreach (var turn in history)
            sb.Append("Khách: ").Append(turn.Question).Append("\nBạn đã trả lời: ").Append(JsonSerializer.Serialize(turn.Answer, Json)).Append('\n');
        return sb.Append("</cac_cau_truoc>\n\nCâu hỏi mới của khách: ").Append(question).ToString();
    }

    private static JsonDocument? TryParse(string raw)
    {
        try { return JsonDocument.Parse(raw); }
        catch (JsonException) { return null; }
    }

    private static JsonElement Property(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var value) ? value : default;

    private static string? Text(JsonElement e, string name) => Property(e, name) is { ValueKind: JsonValueKind.String } v ? v.GetString() : null;

    private static long Number(JsonElement e, string name) =>
        Property(e, name) is { ValueKind: JsonValueKind.Number } v && v.TryGetInt64(out var n) ? n : 0;

    private static IEnumerable<JsonElement> Items(JsonElement e) => e.ValueKind == JsonValueKind.Array ? e.EnumerateArray() : [];

    /// <summary>
    /// Lỗi nằm ở <c>error</c>, hoặc ở <c>errors[]</c> khi Google vẫn trả 200 nhưng không sinh được câu trả lời. Có hai kiểu:
    /// <c>code</c> bằng chữ, hoặc <c>code</c> là số kèm lý do trong <c>details[].reason</c> và <c>status</c>.
    /// </summary>
    private static string? ErrorCode(JsonElement root)
    {
        var error = Property(root, "error");
        return Text(error, "code")
            ?? Items(Property(error, "details")).Select(x => Text(x, "reason")).FirstOrDefault(r => r != null)
            ?? Text(error, "status")
            ?? Items(Property(root, "errors")).Select(x => Text(x, "code")).FirstOrDefault(c => c != null);
    }

    private static string ErrorMessage(JsonElement root)
    {
        var message = Text(Property(root, "error"), "message") ?? "";
        return message.Length <= 300 ? message : message[..300];
    }

    /// <summary>Chữ của bước <c>model_output</c>; bỏ qua bước <c>thought</c> (mô hình tự suy nghĩ).</summary>
    private static string AnswerText(JsonElement root) => string.Concat(
        Items(Property(root, "steps")).Where(s => Text(s, "type") == "model_output")
            .SelectMany(s => Items(Property(s, "content"))).Where(c => Text(c, "type") == "text").Select(c => Text(c, "text")));

    private static AssistantModelAnswer? Parse(string text)
    {
        try
        {
            var answer = JsonSerializer.Deserialize<AssistantModelAnswer>(text, Json);
            return string.IsNullOrWhiteSpace(answer?.Reply) ? null : answer with { ProductIds = answer.ProductIds ?? [] };
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
