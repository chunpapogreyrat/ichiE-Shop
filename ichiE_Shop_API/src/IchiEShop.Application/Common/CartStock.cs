namespace IchiEShop.Application.Common;

/// <summary>
/// Giới hạn số lượng trong giỏ theo tồn kho. Giỏ chặn sớm để khách biết ngay; nơi quyết định cuối cùng vẫn là lúc đặt hàng
/// (OrderService kiểm bản sao tồn, Inventory giữ hàng thật).
/// </summary>
public static class CartStock
{
    /// <summary>Số lượng tối đa một dòng giỏ được chứa: tồn kho, không quá <see cref="InputRules.MaxQuantityPerLine"/>.</summary>
    public static int Max(int stock) => Math.Clamp(stock, 0, InputRules.MaxQuantityPerLine);

    /// <summary>Câu báo khi không thêm được <paramref name="adding"/> cái vào dòng đang có <paramref name="inCart"/> cái; null = thêm được.</summary>
    public static string? AddError(int stock, int inCart, int adding)
    {
        var max = Max(stock);
        if (max == 0) return "Sản phẩm này tạm hết hàng.";
        if ((long)inCart + Math.Max(1, adding) <= max) return null;
        var limit = LimitText(stock);
        return inCart > 0 ? $"{limit}, giỏ của bạn đã có {inCart}." : $"{limit}.";
    }

    /// <summary>"Chỉ còn 21 sản phẩm" hoặc, khi hàng còn nhiều hơn mức cho phép, "Mỗi sản phẩm mua tối đa 99 cái".</summary>
    public static string LimitText(int stock) => stock > InputRules.MaxQuantityPerLine
        ? $"Mỗi sản phẩm mua tối đa {InputRules.MaxQuantityPerLine} cái"
        : $"Chỉ còn {Max(stock)} sản phẩm";
}
