namespace IchiEShop.Application.Common;

/// <summary>
/// Trợ lý AI trong khung chat (mục "Assistant" / biến môi trường Assistant__*) — gọi Claude API của Anthropic.
/// <b>ApiKey là bí mật, chỉ đặt bằng biến môi trường / user-secrets</b>; để trống thì khung chat ẩn phần hỏi AI và chỉ còn
/// hướng dẫn khách sang Zalo / Messenger của shop.
/// </summary>
public class AssistantOptions
{
    public const string Section = "Assistant";

    /// <summary>Số ký tự tối đa của một câu hỏi.</summary>
    public const int MaxQuestionLength = 500;

    public string ApiKey { get; set; } = string.Empty;
    /// <summary>Mô hình Claude: <c>claude-haiku-5-5</c> (chủ shop chọn, rẻ nhất), <c>claude-sonnet-5-5</c> hoặc <c>claude-opus-5-5</c>.</summary>
    public string Model { get; set; } = "claude-haiku-5-5";
    /// <summary>Số câu mỗi khách được hỏi trong một ngày (giờ Việt Nam).</summary>
    public int DailyLimit { get; set; } = 10;
    /// <summary>Tổng số câu cả shop trong một ngày — chặn chi phí khi có quá nhiều khách (hoặc ai đó cố tình phá).</summary>
    public int ShopDailyLimit { get; set; } = 100;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(Model) && DailyLimit > 0;
}
