namespace IchiEShop.WebMvc.Models;

public class CartLine
{
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public int? ConsignmentItemId { get; set; }
    /// <summary>"Limited · Đỏ" hoặc "Hàng 2nd · Như mới" — null khi sản phẩm không có biến thể.</summary>
    public string? VariantName { get; set; }
    public string Key => CartItem.MakeKey(ProductId, VariantId, ConsignmentItemId);
    public bool IsUsed => ConsignmentItemId.HasValue;
    public string Name { get; set; } = "";
    public string? Image { get; set; }
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    public string? ProductStatus { get; set; }
    public string? Grade { get; set; }
    public string? Scale { get; set; }
    public int Quantity { get; set; }
    /// <summary>Tồn kho của dòng (biến thể hoặc sản phẩm) — bản sao ở Catalog. Món 2nd luôn là 1.</summary>
    public int Stock { get; set; }
    public int MaxQuantity => IchiEShop.Application.Common.CartStock.Max(Stock);
    /// <summary>Giỏ đang giữ nhiều hơn số còn bán (giỏ cũ, hoặc người khác vừa mua) → phải giảm mới đặt hàng được.</summary>
    public bool OverStock => Quantity > MaxQuantity;
    public decimal LineTotal => Price * Quantity;
}

public class CartVm
{
    public List<CartLine> Lines { get; set; } = new();
    public string? CouponCode { get; set; }
    public decimal DiscountAmount { get; set; }
    /// <summary>Số lượng sản phẩm còn trong giỏ nhưng lần này chưa đọc được thông tin (dịch vụ sản phẩm lỗi tạm thời) — không hiện, không xóa.</summary>
    public int Unloaded { get; set; }
    public string? UnloadedNotice => Unloaded == 0 ? null
        : $"Shop đang chập chờn nên chưa tải được {Unloaded} sản phẩm trong giỏ. Giỏ của bạn vẫn còn nguyên, bạn tải lại trang sau ít phút nhé.";
    public bool HasOverStock => Lines.Any(l => l.OverStock);
    public decimal Subtotal => Lines.Sum(l => l.LineTotal);
    public decimal Total => Math.Max(Subtotal - DiscountAmount, 0);
}
