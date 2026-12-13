namespace IchiEShop.Application.Common;

/// <summary>Cấu hình xử lý đơn (mục "Orders" / biến môi trường Orders__*).</summary>
public class OrderOptions
{
    public const string Section = "Orders";

    /// <summary>Đơn chọn trả trước (VNPay, ZaloPay, chuyển khoản) mà chưa trả tiền sau ngần này giờ thì tự hủy, trả hàng về kho. 0 = tắt.</summary>
    public int UnpaidExpireHours { get; set; } = 24;

    /// <summary>Bao lâu quét đơn quá hạn một lần (phút, 1–1440).</summary>
    public int UnpaidCheckMinutes { get; set; } = 10;
}

/// <summary>
/// Đơn nào phải trả tiền trước và hạn trả là khi nào. Chuyển khoản chỉ có hạn khi shop nối SePay: không có SePay thì tiền về do
/// admin xác nhận tay, tự hủy sẽ hủy nhầm đơn khách đã chuyển mà shop chưa kịp bấm xác nhận.
/// </summary>
public class UnpaidOrderPolicy
{
    private readonly TimeSpan _holdFor;

    public UnpaidOrderPolicy(OrderOptions orders, SePayOptions sePay)
    {
        _holdFor = TimeSpan.FromHours(Math.Max(0, orders.UnpaidExpireHours));
        Methods = !Enabled ? [] : sePay.IsConfigured ? ["VNPAY", "ZALOPAY", "BANK"] : ["VNPAY", "ZALOPAY"];
    }

    public bool Enabled => _holdFor > TimeSpan.Zero;
    public int HoldHours => (int)_holdFor.TotalHours;

    /// <summary>Các phương thức có hạn trả tiền.</summary>
    public IReadOnlyList<string> Methods { get; }

    /// <summary>Đơn đặt trước mốc này là đã quá hạn.</summary>
    public DateTime ExpiredBefore(DateTime now) => now - _holdFor;

    /// <summary>Hạn trả tiền của đơn; null = đơn không có hạn (COD, đã trả, đã xử lý, hoặc tính năng đang tắt).</summary>
    public DateTime? PayBefore(string? method, string? paymentStatus, string? orderStatus, DateTime createdAt) =>
        paymentStatus == PaymentStatuses.Unpaid && orderStatus == OrderStatuses.Pending
        && Methods.Contains(method ?? "", StringComparer.OrdinalIgnoreCase)
            ? createdAt + _holdFor
            : null;
}
