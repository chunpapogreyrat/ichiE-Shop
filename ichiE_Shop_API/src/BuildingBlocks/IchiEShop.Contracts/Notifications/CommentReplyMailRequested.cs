namespace IchiEShop.Contracts.Notifications;

/// <summary>
/// Yêu cầu gửi thư báo khách: shop vừa trả lời bình luận sản phẩm. Core ghi vào outbox cùng giao dịch với câu trả lời, rồi
/// consumer của chính Core gửi thư (cùng cách với <see cref="OrderMailRequested"/>).
/// </summary>
/// <remarks>Mỗi sự kiện là một thư cho một khách: gửi lỗi cho người này rồi thử lại thì người kia không bị nhận lặp.</remarks>
public record CommentReplyMailRequested
{
    /// <summary>Câu trả lời của shop.</summary>
    public int ReplyId { get; init; }

    /// <summary>Bình luận của khách được trả lời — người viết bình luận này nhận thư.</summary>
    public int QuestionId { get; init; }

    public DateTime RequestedAt { get; init; }
}
