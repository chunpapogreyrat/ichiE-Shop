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
    public decimal LineTotal => Price * Quantity;
}

public class CartVm
{
    public List<CartLine> Lines { get; set; } = new();
    public string? CouponCode { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal Subtotal => Lines.Sum(l => l.LineTotal);
    public decimal Total => Math.Max(Subtotal - DiscountAmount, 0);
}
