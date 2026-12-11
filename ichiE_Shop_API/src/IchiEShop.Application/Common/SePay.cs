using System.Globalization;
using System.Text.RegularExpressions;

namespace IchiEShop.Application.Common;

/// <summary>
/// Cấu hình SePay (mục "SePay" / biến môi trường SePay__*) — tự xác nhận đơn "Chuyển khoản ngân hàng" khi tiền về tài khoản
/// của shop. <b>ApiToken chỉ đặt bằng biến môi trường / user-secrets</b>. Token tạo trong Test mode chỉ chạy trên
/// <c>userapi-sandbox.sepay.vn</c>; chạy thật đổi <see cref="ApiBase"/> sang <c>https://userapi.sepay.vn/v2/</c>.
/// </summary>
public class SePayOptions
{
    public const string Section = "SePay";

    /// <summary>Token API (Bearer) tạo ở Cấu hình công ty → API Access.</summary>
    public string ApiToken { get; set; } = string.Empty;
    public string ApiBase { get; set; } = "https://userapi-sandbox.sepay.vn/v2/";
    /// <summary>Tên ngân hàng theo SePay/VietQR (vd "MBBank", "Vietcombank") — dùng vẽ mã QR.</summary>
    public string Bank { get; set; } = string.Empty;
    /// <summary>Tên ngân hàng hiển thị cho khách (trống → dùng <see cref="Bank"/>).</summary>
    public string BankDisplayName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    /// <summary>Dịch vụ vẽ ảnh VietQR của SePay (miễn phí, không cần khóa).</summary>
    public string QrBase { get; set; } = "https://qr.sepay.vn/img";
    /// <summary>Chu kỳ máy chủ tự quét giao dịch mới (giây, 10–600). 0 = tắt quét nền.</summary>
    public int PollSeconds { get; set; } = 30;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiToken) && !string.IsNullOrWhiteSpace(Bank) && !string.IsNullOrWhiteSpace(AccountNumber);
}

/// <summary>Nhận diện mã đơn trong nội dung chuyển khoản và dựng ảnh VietQR.</summary>
public static partial class SePayMatcher
{
    // Mã đơn: "ICE" + yyMMdd + 6 số (OrderService.GenerateOrderCodeAsync). Ngân hàng có thể viết thường hoặc chèn chữ
    // trước/sau ("IBFT ICE261211123456 thanh toan"), nên tìm theo mẫu chứ không so khớp cả chuỗi.
    [GeneratedRegex(@"ICE\d{12}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OrderCodeRegex();

    public static IReadOnlyList<string> OrderCodes(string? content) =>
        string.IsNullOrWhiteSpace(content)
            ? Array.Empty<string>()
            : OrderCodeRegex().Matches(content).Select(m => m.Value.ToUpperInvariant()).Distinct().ToList();

    /// <summary>Ảnh VietQR có sẵn số tiền và nội dung = mã đơn (khách quét bằng app ngân hàng bất kỳ).</summary>
    public static string QrUrl(SePayOptions o, decimal amount, string content) =>
        $"{o.QrBase.TrimEnd('?')}?acc={Uri.EscapeDataString(o.AccountNumber.Trim())}&bank={Uri.EscapeDataString(o.Bank.Trim())}"
        + $"&amount={((long)decimal.Round(amount, 0, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture)}"
        + $"&des={Uri.EscapeDataString(content)}&template=compact";
}
