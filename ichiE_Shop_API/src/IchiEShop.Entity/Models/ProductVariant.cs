namespace IchiEShop.Entity.Models;

/// <summary>
/// Biến thể hàng MỚI của một sản phẩm: tổ hợp Phiên bản (vd "Limited", "Standard") × Màu (vd "Đỏ"). Có thể để trống
/// một trong hai chiều. Giá riêng là tùy chọn — trống thì dùng giá của sản phẩm. Hàng CŨ không nằm ở đây mà là các món
/// Chợ 2nd (<see cref="ConsignmentItem"/>) đang bán có BaseProductSlug trỏ về sản phẩm (mỗi món 1 chiếc).
/// </summary>
public class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? Edition { get; set; }
    public string? Color { get; set; }
    public string? SKU { get; set; }
    public decimal? Price { get; set; }
    public decimal? SalePrice { get; set; }
    /// <summary>Bản sao tồn từ Inventory service (microservice G3) — xem Product.StockQuantity.</summary>
    public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int Position { get; set; }
    public Product Product { get; set; } = null!;
}
