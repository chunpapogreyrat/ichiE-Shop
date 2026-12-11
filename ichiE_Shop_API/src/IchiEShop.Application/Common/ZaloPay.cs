using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace IchiEShop.Application.Common;

/// <summary>
/// Cấu hình cổng ZaloPay (mục "ZaloPay" trong appsettings / biến môi trường ZaloPay__*). AppId, Key1, Key2 lấy ở trang quản lý
/// merchant sandbox (<c>sbmc.zalopay.vn</c>) — <b>Key1/Key2 chỉ đặt bằng user-secrets hoặc biến môi trường</b>.
/// </summary>
public class ZaloPayOptions
{
    public const string Section = "ZaloPay";

    /// <summary>app_id — mã ứng dụng của shop trên ZaloPay.</summary>
    public string AppId { get; set; } = string.Empty;
    /// <summary>key1 — ký yêu cầu gửi đi (tạo đơn, tra cứu).</summary>
    public string Key1 { get; set; } = string.Empty;
    /// <summary>key2 — kiểm dữ liệu ZaloPay gửi về (trang quay về, callback).</summary>
    public string Key2 { get; set; } = string.Empty;
    /// <summary>Địa chỉ API (mặc định môi trường thử). Chạy thật: <c>https://openapi.zalopay.vn/v2/</c>.</summary>
    public string Endpoint { get; set; } = "https://sb-openapi.zalopay.vn/v2/";
    /// <summary>Trang của shop mà ZaloPay đưa khách quay về sau khi thanh toán (Web MVC).</summary>
    public string RedirectUrl { get; set; } = "http://localhost:5200/Checkout/ZaloPayReturn";
    /// <summary>Địa chỉ công khai ZaloPay gọi khi thanh toán thành công. Trống → không gửi (localhost không nhận được callback).</summary>
    public string CallbackUrl { get; set; } = string.Empty;
    /// <summary>Số phút đơn ZaloPay còn hiệu lực (5–60).</summary>
    public int ExpireMinutes { get; set; } = 15;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(AppId) && !string.IsNullOrWhiteSpace(Key1) && !string.IsNullOrWhiteSpace(Key2);
}

/// <summary>
/// Ký và kiểm chữ ký theo đặc tả ZaloPay v2: HMAC-SHA256, hex chữ thường, các trường ghép bằng "|" theo thứ tự cố định.
/// </summary>
public static class ZaloPaySigner
{
    private static readonly TimeZoneInfo VnZone = TimeZoneInfo.CreateCustomTimeZone("VN", TimeSpan.FromHours(7), "VN", "VN");

    public static string HmacSha256(string key, string data)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }

    /// <summary>mac tạo đơn: <c>app_id|app_trans_id|app_user|amount|app_time|embed_data|item</c> ký bằng key1.</summary>
    public static string OrderMac(string key1, string appId, string appTransId, string appUser, long amount, long appTime,
        string embedData, string item) =>
        HmacSha256(key1, string.Join("|", appId, appTransId, appUser, amount.ToString(CultureInfo.InvariantCulture),
            appTime.ToString(CultureInfo.InvariantCulture), embedData, item));

    /// <summary>mac tra cứu đơn: <c>app_id|app_trans_id|key1</c> ký bằng key1.</summary>
    public static string QueryMac(string key1, string appId, string appTransId) =>
        HmacSha256(key1, string.Join("|", appId, appTransId, key1));

    /// <summary>
    /// Kiểm checksum trang quay về: <c>appid|apptransid|pmcid|bankcode|amount|discountamount|status</c> ký bằng key2.
    /// </summary>
    public static bool VerifyRedirect(IReadOnlyDictionary<string, string?> query, string key2)
    {
        string Q(string k) => query.TryGetValue(k, out var v) ? v ?? string.Empty : string.Empty;
        var checksum = Q("checksum");
        if (checksum.Length == 0) return false;
        var data = string.Join("|", Q("appid"), Q("apptransid"), Q("pmcid"), Q("bankcode"), Q("amount"), Q("discountamount"), Q("status"));
        return FixedEquals(HmacSha256(key2, data), checksum);
    }

    /// <summary>Kiểm mac của callback: HMAC-SHA256(key2, data) với <c>data</c> là chuỗi JSON nguyên văn ZaloPay gửi.</summary>
    public static bool VerifyCallback(string? data, string? mac, string key2) =>
        !string.IsNullOrEmpty(data) && !string.IsNullOrEmpty(mac) && FixedEquals(HmacSha256(key2, data), mac);

    /// <summary>
    /// app_trans_id phải bắt đầu bằng ngày theo giờ Việt Nam <c>yyMMdd_</c> và duy nhất, tối đa 40 ký tự. Phần sau gồm mã đơn
    /// (cắt bớt đầu nếu quá dài) + giờ phút giây phần trăm giây để mỗi lần bấm một mã.
    /// </summary>
    public static string AppTransId(string orderCode, DateTime utcNow)
    {
        var vn = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), VnZone);
        var prefix = vn.ToString("yyMMdd", CultureInfo.InvariantCulture) + "_";
        var suffix = vn.ToString("HHmmssff", CultureInfo.InvariantCulture);
        var room = 40 - prefix.Length - suffix.Length;
        var code = orderCode.Length <= room ? orderCode : orderCode[^room..];
        return prefix + code + suffix;
    }

    /// <summary>Lý do tiếng Việt cho trạng thái ZaloPay trả về khi tra cứu (return_code 1/2/3).</summary>
    public static string Reason(int returnCode, string? message) => returnCode switch
    {
        1 => "Giao dịch thành công",
        2 => string.IsNullOrWhiteSpace(message) ? "Giao dịch thất bại" : message!,
        3 => "Giao dịch đang được ZaloPay xử lý",
        _ => string.IsNullOrWhiteSpace(message) ? "Không rõ kết quả giao dịch" : message!,
    };

    private static bool FixedEquals(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a.ToLowerInvariant()), Encoding.ASCII.GetBytes(b.Trim().ToLowerInvariant()));
}
