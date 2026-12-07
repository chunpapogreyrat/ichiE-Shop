using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace IchiEShop.Application.DTOs;

/// <summary>Web MVC xin đường dẫn thanh toán VNPay cho một đơn.</summary>
public class CreateVnPayPaymentDto
{
    /// <summary>SĐT người nhận — khách vãng lai dùng để chứng minh là chủ đơn (khách đăng nhập không cần).</summary>
    [StringLength(20)]
    public string? Phone { get; set; }

    /// <summary>IP của trình duyệt khách (VNPay yêu cầu vnp_IpAddr). Sai định dạng → dùng 127.0.0.1.</summary>
    [StringLength(45)]
    public string? ClientIp { get; set; }
}

public class VnPayPaymentUrlDto
{
    public string PaymentUrl { get; set; } = null!;
    public string TxnRef { get; set; } = null!;
    public decimal Amount { get; set; }
}

/// <summary>Kết quả xử lý dữ liệu VNPay gửi về (trang quay về hoặc IPN).</summary>
public class VnPayResultDto
{
    /// <summary>Mã trả lời theo chuẩn IPN của VNPay: 00 xác nhận, 01 không thấy đơn, 02 đã xử lý, 04 sai số tiền, 97 sai chữ ký, 99 lỗi khác.</summary>
    public string RspCode { get; set; } = "99";
    public string Message { get; set; } = "Unknown error";

    public string? OrderCode { get; set; }
    /// <summary>Giao dịch lần này có thành công không (chữ ký đúng và VNPay báo 00/00).</summary>
    public bool Success { get; set; }
    /// <summary>Trạng thái thanh toán hiện tại của đơn ("Paid" / "Unpaid").</summary>
    public string? PaymentStatus { get; set; }
    public decimal? Amount { get; set; }
    /// <summary>Lý do tiếng Việt để hiện cho khách.</summary>
    public string? Reason { get; set; }
    public string? TransactionNo { get; set; }
}

/// <summary>Đúng hình dạng JSON VNPay chờ khi gọi IPN: {"RspCode":"00","Message":"Confirm Success"}.</summary>
public class VnPayIpnResponse
{
    [JsonPropertyName("RspCode")] public string RspCode { get; set; } = "99";
    [JsonPropertyName("Message")] public string Message { get; set; } = "Unknown error";
}
