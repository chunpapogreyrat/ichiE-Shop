using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace IchiEShop.Application.DTOs;

/// <summary>Web MVC xin đường dẫn thanh toán ZaloPay cho một đơn.</summary>
public class CreateZaloPayPaymentDto
{
    /// <summary>SĐT người nhận — khách vãng lai dùng để chứng minh là chủ đơn (khách đăng nhập không cần).</summary>
    [StringLength(20)]
    public string? Phone { get; set; }
}

public class ZaloPayPaymentUrlDto
{
    public string PaymentUrl { get; set; } = null!;
    public string AppTransId { get; set; } = null!;
    public decimal Amount { get; set; }
}

/// <summary>Kết quả xử lý khi khách quay về từ ZaloPay (hoặc khi ZaloPay gọi callback).</summary>
public class ZaloPayResultDto
{
    /// <summary>Kiểm chữ ký đạt và tìm thấy giao dịch.</summary>
    public bool Valid { get; set; }
    public string? OrderCode { get; set; }
    /// <summary>Giao dịch lần này đã thành công (ZaloPay xác nhận khi tra cứu, hoặc callback hợp lệ).</summary>
    public bool Success { get; set; }
    /// <summary>ZaloPay còn đang xử lý — đơn giữ trạng thái chờ, khách tải lại trang sau ít giây.</summary>
    public bool Processing { get; set; }
    /// <summary>Trạng thái thanh toán hiện tại của đơn ("Paid" / "Unpaid").</summary>
    public string? PaymentStatus { get; set; }
    public decimal? Amount { get; set; }
    /// <summary>Lý do tiếng Việt để hiện cho khách.</summary>
    public string? Reason { get; set; }
    /// <summary>zp_trans_id — mã giao dịch phía ZaloPay.</summary>
    public string? TransactionNo { get; set; }
}

/// <summary>Thân callback ZaloPay gửi tới: <c>{"data":"&lt;json&gt;","mac":"..","type":1}</c>.</summary>
public class ZaloPayCallbackDto
{
    [JsonPropertyName("data")] public string? Data { get; set; }
    [JsonPropertyName("mac")] public string? Mac { get; set; }
    [JsonPropertyName("type")] public int Type { get; set; }
}

/// <summary>Đúng hình dạng JSON ZaloPay chờ sau callback: 1 = đã nhận, 2 = trùng, -1 = sai mac, 0 = lỗi (ZaloPay gọi lại).</summary>
public class ZaloPayCallbackResponse
{
    [JsonPropertyName("return_code")] public int ReturnCode { get; set; }
    [JsonPropertyName("return_message")] public string ReturnMessage { get; set; } = string.Empty;
}

/// <summary>Kết quả API tạo đơn của ZaloPay (chỉ các trường dùng tới).</summary>
public class ZaloPayCreateResponse
{
    [JsonPropertyName("return_code")] public int ReturnCode { get; set; }
    [JsonPropertyName("return_message")] public string? ReturnMessage { get; set; }
    [JsonPropertyName("sub_return_code")] public int SubReturnCode { get; set; }
    [JsonPropertyName("sub_return_message")] public string? SubReturnMessage { get; set; }
    [JsonPropertyName("order_url")] public string? OrderUrl { get; set; }
    [JsonPropertyName("zp_trans_token")] public string? ZpTransToken { get; set; }
}

/// <summary>Kết quả API tra cứu đơn: return_code 1 thành công, 2 thất bại, 3 đang xử lý/chưa thanh toán.</summary>
public class ZaloPayQueryResponse
{
    [JsonPropertyName("return_code")] public int ReturnCode { get; set; }
    [JsonPropertyName("return_message")] public string? ReturnMessage { get; set; }
    [JsonPropertyName("sub_return_code")] public int SubReturnCode { get; set; }
    [JsonPropertyName("sub_return_message")] public string? SubReturnMessage { get; set; }
    [JsonPropertyName("is_processing")] public bool IsProcessing { get; set; }
    [JsonPropertyName("amount")] public long Amount { get; set; }
    [JsonPropertyName("zp_trans_id")] public long ZpTransId { get; set; }
}
