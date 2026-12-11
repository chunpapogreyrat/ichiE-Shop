using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace IchiEShop.Application.Common;

/// <summary>
/// Cấu hình cổng VNPay (mục "VnPay" trong appsettings / biến môi trường VnPay__*). Mã website và chuỗi bí mật lấy từ email
/// VNPay gửi khi đăng ký sandbox — <b>HashSecret chỉ đặt bằng user-secrets hoặc biến môi trường, không ghi vào appsettings</b>.
/// </summary>
public class VnPayOptions
{
    public const string Section = "VnPay";

    /// <summary>vnp_TmnCode — mã website của shop trên VNPay.</summary>
    public string TmnCode { get; set; } = string.Empty;
    /// <summary>vnp_HashSecret — khóa ký HMAC-SHA512.</summary>
    public string HashSecret { get; set; } = string.Empty;
    /// <summary>Trang thanh toán của VNPay (mặc định môi trường thử).</summary>
    public string PaymentUrl { get; set; } = "https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html";
    /// <summary>Trang của shop mà VNPay đưa khách quay về sau khi thanh toán (Web MVC).</summary>
    public string ReturnUrl { get; set; } = "http://localhost:5200/Checkout/VnPayReturn";
    /// <summary>Số phút trang thanh toán còn hiệu lực.</summary>
    public int ExpireMinutes { get; set; } = 15;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(TmnCode) && !string.IsNullOrWhiteSpace(HashSecret);
}

/// <summary>
/// Ký và kiểm chữ ký theo chuẩn VNPay 2.1.0: sắp tham số vnp_* theo tên (thứ tự byte), ghép "khóa=giá trị" đã URL-encode
/// (khoảng trắng thành "+", hex viết hoa — giống urlencode của PHP mà VNPay dùng) bằng "&amp;", rồi HMAC-SHA512 với HashSecret.
/// </summary>
public static class VnPaySigner
{
    public const string HashParam = "vnp_SecureHash";
    public const string HashTypeParam = "vnp_SecureHashType";

    /// <summary>Chuỗi dữ liệu để ký — cũng chính là query string gửi đi (chưa có chữ ký).</summary>
    public static string BuildData(IEnumerable<KeyValuePair<string, string?>> parameters) =>
        string.Join("&", parameters
            .Where(p => p.Key.StartsWith("vnp_", StringComparison.Ordinal) && p.Key is not HashParam and not HashTypeParam
                        && !string.IsNullOrEmpty(p.Value))
            .OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => WebUtility.UrlEncode(p.Key) + "=" + WebUtility.UrlEncode(p.Value)));

    public static string HmacSha512(string key, string data)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }

    /// <summary>Dựng đường dẫn sang trang thanh toán: <c>{baseUrl}?{dữ liệu}&amp;vnp_SecureHash={chữ ký}</c>.</summary>
    public static string CreateUrl(string baseUrl, IEnumerable<KeyValuePair<string, string?>> parameters, string secret)
    {
        var data = BuildData(parameters);
        return $"{baseUrl}?{data}&{HashParam}={HmacSha512(secret, data)}";
    }

    /// <summary>Kiểm chữ ký các tham số VNPay gửi về (trang quay về hoặc IPN). So sánh thời gian cố định.</summary>
    public static bool Verify(IReadOnlyDictionary<string, string?> query, string secret)
    {
        if (string.IsNullOrEmpty(secret) || !query.TryGetValue(HashParam, out var given) || string.IsNullOrEmpty(given))
            return false;
        var expected = HmacSha512(secret, BuildData(query));
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(given.Trim().ToLowerInvariant()));
    }

    /// <summary>Giờ Việt Nam (UTC+7, không đổi giờ mùa hè) theo định dạng yyyyMMddHHmmss mà VNPay dùng.</summary>
    public static string VnTime(DateTime utc) => utc.AddHours(7).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);

    /// <summary>Đọc ngược thời gian VNPay gửi (giờ Việt Nam) về UTC; sai định dạng → null.</summary>
    public static DateTime? ParseVnTime(string? value) =>
        DateTime.TryParseExact(value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            ? DateTime.SpecifyKind(t.AddHours(-7), DateTimeKind.Utc)
            : null;

    /// <summary>Lý do dễ hiểu cho mã phản hồi của VNPay (vnp_ResponseCode).</summary>
    public static string Reason(string? responseCode) => responseCode switch
    {
        "00" => "Giao dịch thành công",
        "07" => "Đã trừ tiền nhưng giao dịch bị nghi ngờ (cần đối soát với VNPay)",
        "09" => "Thẻ/tài khoản chưa đăng ký Internet Banking",
        "10" => "Xác thực thông tin thẻ/tài khoản sai quá 3 lần",
        "11" => "Hết thời gian chờ thanh toán",
        "12" => "Thẻ/tài khoản bị khóa",
        "13" => "Nhập sai mã OTP",
        "24" => "Khách hủy giao dịch",
        "51" => "Tài khoản không đủ số dư",
        "65" => "Vượt hạn mức giao dịch trong ngày",
        "75" => "Ngân hàng đang bảo trì",
        "79" => "Nhập sai mật khẩu thanh toán quá số lần quy định",
        null or "" => "Không rõ kết quả",
        _ => $"Giao dịch không thành công (mã {responseCode})"
    };
}
