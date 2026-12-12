using System.Text.Encodings.Web;
using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using IchiEShop.Application.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

/// <summary>
/// Gọi Claude API bằng SDK chính thức của Anthropic. Câu trả lời bị ép theo lược đồ JSON (lời đáp + mã sản phẩm + có cần
/// người thật không) nên không phải bóc tách văn bản. Nhật ký chỉ ghi số token, KHÔNG ghi câu hỏi của khách hay khóa API.
/// </summary>
public class ClaudeAssistantModel : IAssistantModel
{
    /// <summary>Gồm cả phần mô hình suy nghĩ trước khi trả lời; câu trả lời thật chỉ vài trăm token.</summary>
    private const int MaxTokens = 4000;

    // Giữ nguyên chữ tiếng Việt (mặc định đổi thành \uXXXX — tốn gấp nhiều lần token).
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly Dictionary<string, JsonElement> AnswerSchema = new()
    {
        ["type"] = JsonSerializer.SerializeToElement("object"),
        ["properties"] = JsonSerializer.SerializeToElement(new
        {
            reply = new { type = "string", description = "Câu trả lời cho khách, chữ thường không markdown." },
            productIds = new
            {
                type = "array",
                items = new { type = "integer" },
                description = "Id sản phẩm gợi ý, tối đa 3, món hợp nhất trước. Rỗng nếu câu hỏi không cần gợi ý."
            },
            contactShop = new { type = "boolean", description = "true khi khách cần người thật của shop." }
        }),
        ["required"] = JsonSerializer.SerializeToElement(new[] { "reply", "productIds", "contactShop" }),
        ["additionalProperties"] = JsonSerializer.SerializeToElement(false)
    };

    private readonly AssistantOptions _options;
    private readonly ILogger<ClaudeAssistantModel> _logger;
    private readonly AnthropicClient _client;

    public ClaudeAssistantModel(HttpClient http, IOptions<AssistantOptions> options, ILogger<ClaudeAssistantModel> logger)
    {
        _options = options.Value;
        _logger = logger;
        _client = new AnthropicClient
        {
            HttpClient = http,
            ApiKey = _options.ApiKey.Trim(),
            Timeout = TimeSpan.FromSeconds(30),
            MaxRetries = 1   // khách đang chờ trong khung chat: thử lại một lần rồi báo bận
        };
    }

    public async Task<AssistantModelAnswer> AskAsync(string instructions, IReadOnlyList<AssistantModelTurn> history, string question, CancellationToken ct)
    {
        var messages = new List<BetaMessageParam>();
        foreach (var turn in history)
        {
            messages.Add(new BetaUserMessageParam { Content = turn.Question });
            messages.Add(new BetaAssistantMessageParam { Content = JsonSerializer.Serialize(turn.Answer, Json) });
        }
        messages.Add(new BetaUserMessageParam { Content = question });

        var request = new MessageCreateParams
        {
            Model = _options.Model.Trim(),
            MaxTokens = MaxTokens,
            // Phần hướng dẫn + danh sách hàng giống nhau ở mọi câu hỏi → lưu đệm, câu sau trong vài phút rẻ hơn nhiều.
            System = new List<BetaTextBlockParam> { new() { Text = instructions, CacheControl = new BetaCacheControlEphemeral() } },
            Messages = messages,
            OutputConfig = new BetaOutputConfig
            {
                Effort = Effort.Low,   // hỏi nhanh đáp gọn
                Format = new BetaJsonOutputFormat { Schema = AnswerSchema }
            }
        };
        // Bộ lọc an toàn từ chối nhầm thì API tự chuyển sang mô hình dự phòng mặc định trong cùng lời gọi.
        // Haiku không có mô hình dự phòng nên không gửi tham số này; khách nhận câu từ chối lịch sự bên dưới.
        if (!request.Model.Raw().Contains("haiku", StringComparison.OrdinalIgnoreCase))
            request = request with { Fallbacks = new Default(), Betas = ["server-side-fallback-2026-07-01"] };

        BetaMessage response;
        try
        {
            response = await _client.Beta.Messages.Create(request, ct);
        }
        catch (AnthropicUnauthorizedException ex)
        {
            _logger.LogError("Claude API từ chối khóa (401) — kiểm tra ANTHROPIC_API_KEY trong .env.");
            throw new AssistantModelException("Khóa Claude API không hợp lệ.", ex);
        }
        catch (AnthropicApiException ex)
        {
            // 400 (sai tên mô hình, hết tiền trong tài khoản…), 429 (quá giới hạn), 5xx / 529 (quá tải).
            _logger.LogWarning("Claude API trả lỗi {Status}: {Type}", (int)ex.StatusCode, ex.GetType().Name);
            throw new AssistantModelException("Claude API trả lỗi.", ex);
        }
        catch (AnthropicException ex)
        {
            _logger.LogWarning("Không gọi được Claude API: {Type}", ex.GetType().Name);
            throw new AssistantModelException("Không gọi được Claude API.", ex);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Claude API không trả lời kịp.");
            throw new AssistantModelException("Claude API quá thời gian chờ.", ex);
        }

        _logger.LogInformation("Trợ lý AI ({Model}): vào {Input} + đệm ghi {CacheWrite} / đọc {CacheRead}, ra {Output} token",
            response.Model.Raw(), response.Usage.InputTokens, response.Usage.CacheCreationInputTokens ?? 0,
            response.Usage.CacheReadInputTokens ?? 0, response.Usage.OutputTokens);

        if (response.StopReason == "refusal")
            return new AssistantModelAnswer("Câu này mình không trả lời được. Bạn hỏi mình về mô hình, giá hoặc chính sách của shop nhé.", [], false);

        var text = string.Concat(response.Content.Select(b => b.TryPickText(out var t) ? t.Text : ""));
        return Parse(text) ?? throw new AssistantModelException($"Câu trả lời của mô hình không đọc được ({response.StopReason?.Raw()}).");
    }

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
