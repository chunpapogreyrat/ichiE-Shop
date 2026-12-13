namespace IchiEShop.Contracts.Notifications;

/// <summary>
/// Yêu cầu gửi thư về một đơn hàng. Core ghi sự kiện này vào outbox **trong cùng giao dịch** với đơn, rồi một consumer
/// của chính Core nhận và gửi thư.
/// </summary>
/// <remarks>
/// Vì sao không gửi thẳng trong lúc đặt hàng: máy chủ thư có thể chậm hoặc lỗi, khách không nên phải chờ — và nếu gửi
/// thẳng mà lỗi thì mất luôn thư. Đi qua outbox thì đơn đã lưu là thư chắc chắn được gửi (gửi bù khi máy chủ thư sống lại).
/// Sự kiện chỉ mang mã đơn và loại thư; nội dung được đọc lại từ CSDL lúc gửi nên luôn khớp trạng thái mới nhất.
/// </remarks>
public record OrderMailRequested
{
    public int OrderId { get; init; }

    /// <summary><c>Placed</c> — đơn vừa đặt; <c>StatusChanged</c> — đơn đổi trạng thái; <c>PaymentReceived</c> — cổng thanh toán báo đã nhận tiền.</summary>
    public string Kind { get; init; } = Placed;

    /// <summary>Trạng thái đơn tại thời điểm yêu cầu (chỉ dùng cho <c>StatusChanged</c>).</summary>
    public string? OrderStatus { get; init; }

    /// <summary>Vì sao đơn bị hủy, để thư nói đúng lý do. Null = shop hủy.</summary>
    public string? CancelReason { get; init; }

    public DateTime RequestedAt { get; init; }

    public const string Placed = "Placed";
    public const string StatusChanged = "StatusChanged";
    public const string PaymentReceived = "PaymentReceived";
    /// <summary>Shop đã trả lại tiền cho đơn đã hủy.</summary>
    public const string Refunded = "Refunded";

    public const string OutOfStock = "OutOfStock";
    public const string Unpaid = "Unpaid";
    public const string CancelledByCustomer = "ByCustomer";
}
