namespace IchiEShop.Catalog.Application.Common;

/// <summary>
/// Giá của biến thể hàng mới — một công thức cho cả hiển thị (trang chi tiết, giỏ) lẫn tính tiền thật khi đặt hàng:
/// biến thể có giá riêng thì dùng giá riêng, không thì dùng giá của sản phẩm; giá khuyến mãi ưu tiên nếu nhỏ hơn giá gốc.
/// </summary>
public static class VariantPricing
{
    public static decimal Effective(decimal? variantPrice, decimal? variantSale, decimal productPrice, decimal? productSale)
    {
        var (basePrice, sale) = Resolve(variantPrice, variantSale, productPrice, productSale);
        return sale.HasValue && sale.Value < basePrice ? sale.Value : basePrice;
    }

    /// <summary>Giá gạch (giá gốc) khi đang giảm, null nếu không giảm.</summary>
    public static decimal? Old(decimal? variantPrice, decimal? variantSale, decimal productPrice, decimal? productSale)
    {
        var (basePrice, sale) = Resolve(variantPrice, variantSale, productPrice, productSale);
        return sale.HasValue && sale.Value < basePrice ? basePrice : null;
    }

    /// <summary>"Limited · Đỏ" — bỏ phần trống.</summary>
    public static string Label(string? edition, string? color) =>
        string.Join(" · ", new[] { edition, color }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()));

    private static (decimal basePrice, decimal? sale) Resolve(decimal? variantPrice, decimal? variantSale, decimal productPrice, decimal? productSale)
    {
        // Biến thể chỉ đặt giá khuyến mãi → giảm trên giá sản phẩm; đặt giá riêng mà không có khuyến mãi → không giảm.
        if (variantPrice.HasValue) return (variantPrice.Value, variantSale);
        return (productPrice, variantSale ?? productSale);
    }
}
