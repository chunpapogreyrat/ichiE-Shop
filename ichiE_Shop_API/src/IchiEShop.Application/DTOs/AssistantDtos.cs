using System.ComponentModel.DataAnnotations;
using IchiEShop.Application.Common;

namespace IchiEShop.Application.DTOs;

/// <summary>Một lượt hỏi – đáp trước đó trong cùng khung chat, trình duyệt gửi lại để trợ lý hiểu câu hỏi nối tiếp.</summary>
public class AssistantTurnDto
{
    public string? Question { get; set; }
    public string? Reply { get; set; }
    public List<int>? ProductIds { get; set; }
    public bool ContactShop { get; set; }
}

public class AssistantVisitorDto
{
    /// <summary>IP của khách do Web MVC chuyển sang (Core chỉ thấy IP của MVC) — dùng đếm lượt của khách chưa đăng nhập.</summary>
    [StringLength(64)]
    public string? ClientIp { get; set; }
}

public class AskAssistantDto : AssistantVisitorDto
{
    [Required(ErrorMessage = "Bạn nhập câu hỏi giúp mình nhé.")]
    [StringLength(AssistantOptions.MaxQuestionLength, ErrorMessage = "Câu hỏi dài quá, bạn rút gọn dưới {1} ký tự nhé.")]
    public string Question { get; set; } = string.Empty;

    public List<AssistantTurnDto>? History { get; set; }

    /// <summary>Khách đã xác nhận đủ 18 tuổi — bắt buộc khi <see cref="AssistantStatusDto.AdultsOnly"/>.</summary>
    public bool AdultConfirmed { get; set; }
}

public class AssistantStatusDto
{
    /// <summary>false = shop chưa bật trợ lý AI → khung chat chỉ hiện Zalo / Messenger.</summary>
    public bool Enabled { get; set; }
    /// <summary>Bên làm ra AI, để nói rõ với khách câu hỏi được gửi đi đâu.</summary>
    public string Provider { get; set; } = string.Empty;
    /// <summary>true = khách phải xác nhận đủ 18 tuổi trước câu đầu tiên (điều khoản Gemini API).</summary>
    public bool AdultsOnly { get; set; }
    public int Limit { get; set; }
    public int Remaining { get; set; }
}

/// <summary>Kết quả một câu hỏi (<see cref="AssistantAnswerDto.Outcome"/>).</summary>
public static class AssistantOutcomes
{
    public const string Answered = "Answered";
    /// <summary>Khách đã dùng hết lượt hôm nay.</summary>
    public const string VisitorLimit = "VisitorLimit";
    /// <summary>Cả shop đã dùng hết lượt hôm nay.</summary>
    public const string ShopLimit = "ShopLimit";
    /// <summary>Chưa bật, hoặc gọi AI không thành công — lượt hỏi được trả lại.</summary>
    public const string Unavailable = "Unavailable";
}

public class AssistantAnswerDto
{
    public string Outcome { get; set; } = AssistantOutcomes.Answered;
    /// <summary>Câu để hiện cho khách — luôn có, kể cả khi hết lượt hoặc lỗi.</summary>
    public string Reply { get; set; } = string.Empty;
    /// <summary>true → khung chat hiện nút Zalo / Messenger ngay dưới câu trả lời.</summary>
    public bool ContactShop { get; set; }
    public List<AssistantProductDto> Products { get; set; } = new();
    public int Limit { get; set; }
    public int Remaining { get; set; }
}

public class AssistantProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsPreOrder { get; set; }
}
