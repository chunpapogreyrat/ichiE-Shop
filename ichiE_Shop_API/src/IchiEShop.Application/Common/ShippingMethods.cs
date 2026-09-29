namespace IchiEShop.Application.Common;

/// <summary>
/// Phương thức vận chuyển và cách tính phí — nguồn chân lý duy nhất, dùng cả ở <c>OrderService.CreateAsync</c>
/// (tính phí THẬT khi đặt hàng) lẫn <c>CheckoutController.Index</c> (xem trước ở MVC, gọi trực tiếp vì WebMvc
/// đã tham chiếu Application). Trước Sprint B3 hai nơi này lệch nhau: khách chọn "Hỏa tốc" trên giao diện nhưng
/// server luôn tính theo giá tiêu chuẩn (R5).
/// </summary>
public static class ShippingMethods
{
    public const string Standard = "Giao hàng tiêu chuẩn";
    public const string Express = "Giao hàng hỏa tốc";

    private static readonly Dictionary<string, decimal> BaseFees = new(StringComparer.OrdinalIgnoreCase)
    {
        [Standard] = 30_000m,
        [Express] = 55_000m
    };

    /// <summary>Đơn từ ngưỡng này được miễn phí ship — chỉ áp dụng cho giao hàng tiêu chuẩn (hỏa tốc là dịch vụ
    /// trả thêm để giao nhanh, không có lý do gì miễn phí theo giá trị đơn).</summary>
    public const decimal FreeShipThreshold = 500_000m;

    /// <summary>Phí vận chuyển thật, tính từ phương thức đã chọn + tạm tính đơn hàng.
    /// Giá trị <paramref name="method"/> lạ hoặc rỗng (dữ liệu cũ, lỗi client) → coi như tiêu chuẩn, không tính
    /// nhầm sang phí cao hơn những gì khách nhìn thấy.</summary>
    public static decimal CalculateFee(string? method, decimal subtotal)
    {
        var isExpress = string.Equals(method, Express, StringComparison.OrdinalIgnoreCase);
        var fee = isExpress ? BaseFees[Express] : BaseFees[Standard];
        if (isExpress) return fee;
        return subtotal >= FreeShipThreshold ? 0 : fee;
    }
}
