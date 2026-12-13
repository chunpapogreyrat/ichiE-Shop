namespace IchiEShop.Application.Common;

/// <summary>
/// Trợ lý AI trong khung chat (mục "Assistant" / biến môi trường Assistant__*) — Gemini của Google (bậc miễn phí), Workers AI
/// của Cloudflare (miễn phí) hoặc Claude của Anthropic (trả tiền), chọn theo tên mô hình.
/// <b>ApiKey là bí mật, chỉ đặt bằng biến môi trường / user-secrets</b>; để trống thì khung chat ẩn phần hỏi AI và chỉ còn
/// hướng dẫn khách sang Zalo / Messenger của shop.
/// </summary>
public class AssistantOptions
{
    public const string Section = "Assistant";

    /// <summary>Số ký tự tối đa của một câu hỏi.</summary>
    public const int MaxQuestionLength = 500;

    public string ApiKey { get; set; } = string.Empty;
    /// <summary>
    /// Tên mô hình: <c>gemini-…</c> thì gọi Google, <c>@cf/…</c> thì gọi Cloudflare, <c>claude-…</c> thì gọi Anthropic. Với Gemini và Cloudflare ghi được nhiều mô hình cách
    /// nhau bằng dấu phẩy: cái đầu không trả lời được thì dùng cái sau.
    /// </summary>
    public string Model { get; set; } = "gemini-3.5-flash-lite,gemini-3.6-flash";
    /// <summary>Địa chỉ Gemini API (đổi khi thử với máy chủ giả).</summary>
    public string GeminiApiBase { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
    /// <summary>Mã tài khoản Cloudflare (không bí mật), bắt buộc khi dùng mô hình <c>@cf/…</c>.</summary>
    public string CloudflareAccountId { get; set; } = string.Empty;
    public string CloudflareApiBase { get; set; } = "https://api.cloudflare.com/client/v4";
    /// <summary>Số câu mỗi khách được hỏi trong một ngày (giờ Việt Nam).</summary>
    public int DailyLimit { get; set; } = 10;
    /// <summary>Tổng số câu cả shop trong một ngày — chặn chi phí khi có quá nhiều khách (hoặc ai đó cố tình phá).</summary>
    public int ShopDailyLimit { get; set; } = 100;

    public string[] ModelIds => Model.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    public bool UsesGemini => ModelIds.FirstOrDefault()?.StartsWith("gemini", StringComparison.OrdinalIgnoreCase) == true;
    public bool UsesCloudflare => ModelIds.FirstOrDefault()?.StartsWith("@cf/", StringComparison.OrdinalIgnoreCase) == true;
    /// <summary>Điều khoản Gemini API chỉ cho người từ 18 tuổi dùng → khách phải xác nhận trước câu đầu tiên.</summary>
    public bool AdultsOnly => UsesGemini;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey) && ModelIds.Length > 0 && DailyLimit > 0
        && (!UsesCloudflare || !string.IsNullOrWhiteSpace(CloudflareAccountId));
}
