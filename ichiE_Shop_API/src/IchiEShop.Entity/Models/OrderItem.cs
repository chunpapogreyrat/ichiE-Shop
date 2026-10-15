namespace IchiEShop.Entity.Models;

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int? ProductId { get; set; }
    public string ProductName { get; set; } = null!;

    /// <summary>Biến thể hàng mới đã chọn (nếu có) — null khi sản phẩm không có biến thể.</summary>
    public int? VariantId { get; set; }

    /// <summary>Món Chợ 2nd đã mua (hàng cũ, 1 chiếc) — null với hàng mới.</summary>
    public int? ConsignmentItemId { get; set; }

    /// <summary>Tên biến thể chụp lại lúc đặt (vd "Limited · Đỏ", "Hàng 2nd · Như mới") — giữ đúng dù biến thể bị sửa/xóa sau đó.</summary>
    public string? VariantName { get; set; }
    public string? SKU { get; set; }
    public string? ImageUrl { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public Order Order { get; set; } = null!;
    public Product? Product { get; set; }
}
