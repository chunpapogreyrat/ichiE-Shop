using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Common;

/// <summary>
/// Giá hiển thị của sản phẩm — một quy tắc cho thẻ sản phẩm, trang chi tiết và giỏ. Có hai cách khai giảm giá: giá khuyến
/// mãi (<c>SalePrice</c> &lt; <c>Price</c>) hoặc giá gốc / thị trường (<c>OldPrice</c> &gt; <c>Price</c>).
/// </summary>
public static class ProductPriceView
{
    public static decimal Current(ProductDto p) => p.SalePrice is { } sale && sale < p.Price ? sale : p.Price;

    /// <summary>Giá gạch ngang; null khi không có giá nào cao hơn giá đang bán.</summary>
    public static decimal? Old(ProductDto p) =>
        p.OldPrice is { } old && old > p.Price ? old
        : p.SalePrice is { } sale && sale < p.Price ? p.Price
        : null;

    /// <summary>Phần trăm giảm; 0 = không có số để hiện (nhãn chỉ ghi "Sale").</summary>
    public static int Percent(ProductDto p) =>
        p.DiscountPercent is > 0 ? p.DiscountPercent.Value
        : Old(p) is { } old ? (int)Math.Round((1 - Current(p) / old) * 100)
        : 0;

    public static string Badge(ProductDto p) => Percent(p) is > 0 and var pct ? $"-{pct}%" : "Sale";

    /// <summary>Giá gạch ngang của biến thể: giá riêng của biến thể, không có thì theo sản phẩm nếu hai bên cùng giá bán.</summary>
    public static decimal? Old(ProductDto p, ProductVariantDto v) =>
        v.OldPrice ?? (v.EffectivePrice == Current(p) ? Old(p) : null);
}
