namespace IchiEShop.Application.Common;

/// <summary>
/// Trạng thái xử lý của đơn và các bước chuyển hợp lệ — một nguồn cho API và trang quản trị.
/// Đơn chỉ đi tới (được phép bỏ qua bước, vd khách nhận tại shop), hủy được cho tới trước khi hoàn thành. "Hoàn thành" và
/// "Đã hủy" là điểm cuối: mở lại sẽ làm sai kho, lượt bán và doanh thu.
/// </summary>
public static class OrderStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Delivering = "Delivering";
    public const string Completed = "Completed";
    public const string Cancelled = PaymentStatuses.CancelledOrder;

    private static readonly string[] Flow = [Pending, Confirmed, Delivering, Completed];

    public static bool IsFinal(string? status) => status is Completed or Cancelled;

    public static bool CanChange(string? from, string to) =>
        !IsFinal(from) && (to == Cancelled || Array.IndexOf(Flow, to) > Array.IndexOf(Flow, from));

    /// <summary>Các trạng thái có thể chuyển tới từ <paramref name="from"/>, theo thứ tự xử lý, "Đã hủy" ở cuối. Rỗng = điểm cuối.</summary>
    public static IReadOnlyList<string> NextOf(string? from) =>
        [.. Flow.Append(Cancelled).Where(to => CanChange(from, to))];
}
