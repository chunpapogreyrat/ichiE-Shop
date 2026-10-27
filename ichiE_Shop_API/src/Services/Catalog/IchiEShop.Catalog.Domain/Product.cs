using IchiEShop.Catalog.Domain;

namespace IchiEShop.Catalog.Domain;

public class Product : AuditableEntity
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public int? BrandId { get; set; }
    public int? SeriesId { get; set; }
    public int? SupplierId { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string SKU { get; set; } = null!;
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public string? Grade { get; set; }
    public string? Scale { get; set; }
    public string? Material { get; set; }
    public decimal Price { get; set; }
    public decimal? SalePrice { get; set; }
    public decimal? OldPrice { get; set; }
    public int? DiscountPercent { get; set; }
    /// <summary>
    /// Tồn kho — BẢN SAO của Inventory service (nơi duy nhất quyết định tồn), cập nhật bằng sự kiện ProductStockChanged.
    /// Catalog dùng để hiển thị / lọc "còn hàng"; lúc tạo sản phẩm là tồn ban đầu gửi cho Inventory.
    /// </summary>
    public int StockQuantity { get; set; }

    /// <summary>Phiên bản tồn mới nhất đã áp từ Inventory — sự kiện cũ hơn đến trễ bị bỏ qua.</summary>
    public long StockVersion { get; set; }
    public string ProductStatus { get; set; } = "Available";
    public bool IsFeatured { get; set; }
    public bool IsPreOrder { get; set; }
    public decimal Rating { get; set; }
    public int ReviewCount { get; set; }
    public int ViewCount { get; set; }

    /// <summary>Lượt bán — Core (nơi giữ đơn hàng) báo qua sự kiện ProductSalesChanged. Rating / ReviewCount tương tự (ProductRatingAdjusted).</summary>
    public int SoldCount { get; set; }
    public byte[] RowVersion { get; set; } = null!;

    public Category Category { get; set; } = null!;
    public Brand? Brand { get; set; }
    public Series? Series { get; set; }
    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
}
