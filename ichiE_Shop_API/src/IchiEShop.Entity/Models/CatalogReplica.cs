namespace IchiEShop.Entity.Models;

/// <summary>
/// BẢN SAO CHỈ-ĐỌC của sản phẩm (bảng <c>CatalogProducts</c>) — dữ liệu gốc ở Catalog service (microservice G4). Cập nhật bằng
/// sự kiện: <c>ProductCatalogChanged</c> (Catalog) cho thông tin / giá / ảnh, <c>ProductStockChanged</c> (Inventory) cho tồn.
/// Core dùng để: đặt hàng (giá, biến thể, kiểm nhanh tồn), trang yêu thích, đánh giá, dashboard, báo cáo doanh thu, Chợ 2nd.
/// Lượt bán và điểm đánh giá do chính Core cập nhật (đơn hàng, đánh giá là dữ liệu của Core) rồi báo lại Catalog.
/// </summary>
public class CatalogProduct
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
    public string? Grade { get; set; }
    public string? Scale { get; set; }
    public decimal Price { get; set; }
    public decimal? SalePrice { get; set; }
    public decimal? OldPrice { get; set; }
    public int? DiscountPercent { get; set; }
    public int StockQuantity { get; set; }
    public long StockVersion { get; set; }
    public string ProductStatus { get; set; } = "Available";
    public bool IsFeatured { get; set; }
    public bool IsPreOrder { get; set; }
    public decimal Rating { get; set; }
    public int ReviewCount { get; set; }
    public int SoldCount { get; set; }
    public string? PrimaryImageUrl { get; set; }
    public bool IsDeleted { get; set; }

    /// <summary>Thời điểm (theo Catalog) của sự kiện danh mục mới nhất đã áp — sự kiện cũ hơn đến trễ thì bỏ qua.</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>Khóa lạc quan: đặt hàng và sự kiện cùng sửa một dòng (lượt bán / tồn) không đè mất của nhau.</summary>
    public byte[] RowVersion { get; set; } = null!;

    public ICollection<CatalogVariant> Variants { get; set; } = new List<CatalogVariant>();
}

/// <summary>Bản sao biến thể (bảng <c>CatalogVariants</c>) — xem <see cref="CatalogProduct"/>.</summary>
public class CatalogVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? Edition { get; set; }
    public string? Color { get; set; }
    public string? SKU { get; set; }
    public decimal? Price { get; set; }
    public decimal? SalePrice { get; set; }
    public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int Position { get; set; }
    public CatalogProduct Product { get; set; } = null!;
}

/// <summary>Bản sao danh mục (bảng <c>CatalogCategories</c>) — dashboard "tỉ trọng đơn theo nhóm sản phẩm".</summary>
public class CatalogCategory
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public int Position { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAt { get; set; }
}
