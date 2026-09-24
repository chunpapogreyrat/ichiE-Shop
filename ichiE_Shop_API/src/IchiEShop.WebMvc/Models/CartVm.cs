namespace IchiEShop.WebMvc.Models;

public class CartLine
{
    public int ProductId { get; set; }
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
