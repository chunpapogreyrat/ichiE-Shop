namespace IchiEShop.Application.Common;

/// <summary>
/// Phương thức thanh toán nhận khi đặt hàng — một nguồn cho API (kiểm hợp lệ) và view (nhãn hiển thị).
/// Bám 4 lựa chọn của checkout.html; thanh toán online hiện là mô phỏng, admin xác nhận đã thu tiền (Sprint B6).
/// </summary>
public static class PaymentMethods
{
    public const string Cod = "COD";

    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        [Cod] = "COD (Thanh toán khi nhận hàng)",
        ["BANK"] = "Chuyển khoản ngân hàng",
        ["MOMO"] = "Ví điện tử MoMo",
        ["VNPAY"] = "Cổng VNPay"
    };

    public static IReadOnlyCollection<string> All => Labels.Keys;

    /// <summary>Rỗng → COD; mã hợp lệ → dạng chuẩn (viết hoa); mã lạ → null (người gọi báo lỗi).</summary>
    public static string? Normalize(string? method)
    {
        if (string.IsNullOrWhiteSpace(method)) return Cod;
        var m = method.Trim();
        return Labels.Keys.FirstOrDefault(k => k.Equals(m, StringComparison.OrdinalIgnoreCase));
    }

    public static string Label(string? method) =>
        method is not null && Labels.TryGetValue(method, out var label) ? label : method ?? string.Empty;
}
