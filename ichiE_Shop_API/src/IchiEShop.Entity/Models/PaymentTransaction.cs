namespace IchiEShop.Entity.Models;

/// <summary>
/// Một lần khách thanh toán trực tuyến cho đơn (hiện là cổng VNPay). Mỗi lần bấm "Thanh toán" tạo một dòng với mã tham chiếu
/// riêng (<see cref="TxnRef"/>), nên khách thử lại sau khi hủy/thất bại không đụng giao dịch cũ; kết quả do cổng báo về
/// (IPN hoặc trang quay về) được ghi lại để tra soát.
/// </summary>
public class PaymentTransaction
{
    public const string StatusPending = "Pending";
    public const string StatusSucceeded = "Succeeded";
    public const string StatusFailed = "Failed";

    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    /// <summary>Tên cổng, vd "VNPAY".</summary>
    public string Provider { get; set; } = null!;
    /// <summary>Mã tham chiếu gửi sang cổng (vnp_TxnRef) — duy nhất.</summary>
    public string TxnRef { get; set; } = null!;
    /// <summary>Số tiền (VND) yêu cầu thanh toán ở lần này.</summary>
    public decimal Amount { get; set; }
    public string Status { get; set; } = StatusPending;

    /// <summary>vnp_ResponseCode / vnp_TransactionStatus cổng trả về ("00" = thành công).</summary>
    public string? ResponseCode { get; set; }
    public string? TransactionStatus { get; set; }
    /// <summary>Mã giao dịch phía cổng (vnp_TransactionNo) — dùng khi đối soát hoặc hoàn tiền.</summary>
    public string? ProviderTransactionNo { get; set; }
    public string? BankCode { get; set; }
    public DateTime? PaidAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
