namespace IchiEShop.Application.Common;

/// <summary>
/// Trạng thái tiền của đơn — một nguồn cho API, trang quản trị, trang khách và thư.
/// "Cần hoàn tiền" KHÔNG lưu riêng mà suy ra: đơn đã hủy nhưng tiền vẫn đang ở shop (<see cref="Paid"/>). Nhờ vậy mọi đường
/// dẫn tới tình huống này đều được nhắc: admin hủy, khách tự hủy, kho hết hàng tự hủy, và tiền về muộn sau khi đơn đã hủy.
/// </summary>
public static class PaymentStatuses
{
    public const string Unpaid = "Unpaid";
    public const string Paid = "Paid";
    /// <summary>Nhân viên đã trả lại tiền cho khách (shop chỉ ghi nhận, không tự chuyển tiền).</summary>
    public const string Refunded = "Refunded";

    /// <summary>Giá trị lọc danh sách đơn ở trang quản trị (không phải trạng thái lưu trong CSDL).</summary>
    public const string NeedsRefundFilter = "NeedsRefund";

    public const string CancelledOrder = "Cancelled";

    public static bool NeedsRefund(string? orderStatus, string? paymentStatus) =>
        orderStatus == CancelledOrder && paymentStatus == Paid;

    public static string Label(string? orderStatus, string? paymentStatus) =>
        NeedsRefund(orderStatus, paymentStatus) ? "Cần hoàn tiền"
        : paymentStatus == Refunded ? "Đã hoàn tiền"
        : paymentStatus == Paid ? "Đã thanh toán" : "Chưa thanh toán";

    /// <summary>Cùng nghĩa với <see cref="Label"/> nhưng nói theo phía khách.</summary>
    public static string CustomerLabel(string? orderStatus, string? paymentStatus) =>
        NeedsRefund(orderStatus, paymentStatus) ? "Đang chờ hoàn tiền" : Label(orderStatus, paymentStatus);

    /// <summary>Màu nhãn admin-badge--*.</summary>
    public static string Tone(string? orderStatus, string? paymentStatus) =>
        NeedsRefund(orderStatus, paymentStatus) ? "amber"
        : paymentStatus == Refunded ? "blue"
        : paymentStatus == Paid ? "green" : "gray";
}
