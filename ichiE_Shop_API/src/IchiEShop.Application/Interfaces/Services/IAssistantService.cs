using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Trợ lý AI trong khung chat: trả lời nhanh và gợi ý vài sản phẩm đang bán.</summary>
public interface IAssistantService
{
    Task<AssistantStatusDto> GetStatusAsync(string? userId, string? clientIp);
    Task<AssistantAnswerDto> AskAsync(AskAssistantDto dto, string? userId, CancellationToken ct = default);
}

/// <summary>Đếm lượt hỏi theo ngày. Giữ chỗ TRƯỚC khi gọi AI nên bấm nhiều lần cùng lúc cũng không vượt hạn mức.</summary>
public interface IAssistantQuota
{
    Task<int> UsedAsync(DateOnly day, string visitorKey);
    Task<AssistantQuotaResult> TakeAsync(DateOnly day, string visitorKey, int visitorLimit, int shopLimit);
    /// <summary>Trả lại lượt đã giữ (gọi AI không thành công thì không tính cho khách).</summary>
    Task ReturnAsync(DateOnly day, string visitorKey);
}

public enum AssistantQuotaResult { Taken, VisitorLimit, ShopLimit }

/// <summary>Lời gọi tới mô hình AI — tách riêng để test không cần mạng.</summary>
public interface IAssistantModel
{
    /// <exception cref="AssistantModelException">Không lấy được câu trả lời (mạng, khóa API, quá tải…).</exception>
    Task<AssistantModelAnswer> AskAsync(string instructions, IReadOnlyList<AssistantModelTurn> history, string question, CancellationToken ct);
}

public record AssistantModelTurn(string Question, AssistantModelAnswer Answer);

public record AssistantModelAnswer(string Reply, IReadOnlyList<int> ProductIds, bool ContactShop);

public class AssistantModelException : Exception
{
    public AssistantModelException(string message, Exception? inner = null) : base(message, inner) { }

    /// <summary>Bậc miễn phí đã hết lượt trong ngày — thử lại ngay cũng không được.</summary>
    public bool QuotaExhausted { get; init; }
}
