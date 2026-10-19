using System.Text.Json;
using System.Text.Json.Serialization;

namespace IchiEShop.Application.Common;

/// <summary>
/// Nội dung giỏ hàng lưu trong cookie (R28 — trước đây ở Session bộ nhớ của MVC, khởi động lại server là mất giỏ).
/// Chuỗi JSON gọn này được MVC mã hóa bằng Data Protection trước khi đặt vào cookie; ở đây chỉ lo định dạng và
/// làm sạch dữ liệu đọc về (cookie là dữ liệu từ trình duyệt — không tin: kẹp số lượng, bỏ dòng sai, giới hạn số dòng).
/// Giá, tồn kho, biến thể vẫn do API kiểm lại khi hiển thị giỏ và khi đặt hàng.
/// </summary>
public static class CartCookieFormat
{
    /// <summary>Số dòng tối đa — giữ cookie dưới ~3KB (giới hạn trình duyệt 4KB/cookie), khớp tối đa 50 dòng/đơn của API.</summary>
    public const int MaxLines = 50;

    public record Line(int ProductId, int? VariantId, int? ConsignmentItemId, int Quantity);
    public record State(IReadOnlyList<Line> Lines, string? CouponCode);

    public static readonly State Empty = new(Array.Empty<Line>(), null);

    // Tên thuộc tính 1 chữ cái cho cookie nhỏ gọn.
    private sealed class Dto
    {
        [JsonPropertyName("l")] public List<int?[]>? Lines { get; set; }
        [JsonPropertyName("c")] public string? Coupon { get; set; }
    }

    public static string Serialize(State state) => JsonSerializer.Serialize(new Dto
    {
        Lines = state.Lines.Take(MaxLines).Select(l => new int?[] { l.ProductId, l.VariantId, l.ConsignmentItemId, l.Quantity }).ToList(),
        Coupon = string.IsNullOrWhiteSpace(state.CouponCode) ? null : state.CouponCode
    });

    /// <summary>Đọc lại; chuỗi hỏng/không đúng định dạng → giỏ trống (không ném lỗi ra trang).</summary>
    public static State Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Empty;
        Dto? dto;
        try { dto = JsonSerializer.Deserialize<Dto>(json); }
        catch (JsonException) { return Empty; }
        if (dto is null) return Empty;

        var lines = new List<Line>();
        foreach (var raw in dto.Lines ?? new())
        {
            if (raw is not { Length: 4 } || raw[0] is not > 0 || raw[3] is null) continue;
            var used = raw[2] is > 0 ? raw[2] : null;
            var line = new Line(raw[0]!.Value, raw[1] is > 0 ? raw[1] : null, used,
                used.HasValue ? 1 : InputRules.ClampQuantity(raw[3]!.Value));   // hàng 2nd luôn 1 chiếc
            if (raw[3] <= 0) continue;
            if (lines.Any(l => l.ProductId == line.ProductId && l.VariantId == line.VariantId && l.ConsignmentItemId == line.ConsignmentItemId)) continue;
            lines.Add(line);
            if (lines.Count == MaxLines) break;
        }
        var coupon = dto.Coupon?.Trim();
        return new State(lines, string.IsNullOrEmpty(coupon) || coupon.Length > 50 ? null : coupon.ToUpperInvariant());
    }
}
