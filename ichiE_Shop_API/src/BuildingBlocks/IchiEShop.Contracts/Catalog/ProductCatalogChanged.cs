namespace IchiEShop.Contracts.Catalog;

/// <summary>
/// Catalog service phát mỗi khi sản phẩm / biến thể / ảnh chính được tạo, sửa, xóa (G3: Core phát; từ G4: Catalog).
/// Mang đủ thông tin cho:
/// <list type="bullet">
/// <item>Inventory — tên, SKU, nhà cung cấp, biến thể, tồn ban đầu (chỉ GIỮ, không sửa).</item>
/// <item>Core — bản sao danh mục (CatalogProducts) để đặt hàng (giá), trang yêu thích, dashboard, báo cáo.</item>
/// </list>
/// Hợp đồng chỉ được THÊM trường (G4 thêm các trường hiển thị) — service cũ bỏ qua trường lạ.
/// </summary>
public record ProductCatalogChanged
{
    public required int ProductId { get; init; }
    public required string Name { get; init; }
    public required string Sku { get; init; }
    public int? SupplierId { get; init; }
    public bool IsDeleted { get; init; }

    /// <summary>Các biến thể (kể cả đang ẩn). Rỗng = sản phẩm không có biến thể, tồn kho tính ở cấp sản phẩm.</summary>
    public IReadOnlyList<CatalogVariant> Variants { get; init; } = Array.Empty<CatalogVariant>();

    /// <summary>
    /// Tồn ban đầu khi bên nhận CHƯA có sản phẩm này (ô "Số lượng tồn kho" lúc tạo sản phẩm; hoặc tồn hiện có khi đồng bộ
    /// lần đầu). Inventory tạo phiếu "Nhập ban đầu"; sản phẩm đã có thì bỏ qua — tồn chỉ đổi qua màn Kho hàng.
    /// </summary>
    public int InitialStock { get; init; }

    public DateTime ChangedAt { get; init; }

    // ---- G4: thông tin hiển thị / giá cho bản sao danh mục ở Core ----
    public string Slug { get; init; } = string.Empty;
    public int CategoryId { get; init; }
    public int? BrandId { get; init; }
    public int? SeriesId { get; init; }
    public string? ShortDescription { get; init; }
    public string? Grade { get; init; }
    public string? Scale { get; init; }
    public decimal Price { get; init; }
    public decimal? SalePrice { get; init; }
    public decimal? OldPrice { get; init; }
    public int? DiscountPercent { get; init; }
    public string ProductStatus { get; init; } = "Available";
    public bool IsFeatured { get; init; }
    public bool IsPreOrder { get; init; }
    public decimal Rating { get; init; }
    public int ReviewCount { get; init; }
    public int SoldCount { get; init; }
    public string? PrimaryImageUrl { get; init; }
}

public record CatalogVariant
{
    public required int VariantId { get; init; }
    public required string Label { get; init; }
    public string? Sku { get; init; }
    public bool IsActive { get; init; } = true;

    /// <summary>Như <see cref="ProductCatalogChanged.InitialStock"/>, cho biến thể bên nhận chưa có.</summary>
    public int InitialStock { get; init; }

    // ---- G4 ----
    public string? Edition { get; init; }
    public string? Color { get; init; }
    public decimal? Price { get; init; }
    public decimal? SalePrice { get; init; }
    public string? ImageUrl { get; init; }
    public int Position { get; init; }
}

/// <summary>Danh mục sản phẩm được tạo / sửa / xóa ở Catalog — Core giữ bản sao (dashboard tỉ trọng theo danh mục).</summary>
public record CategoryCatalogChanged
{
    public required int CategoryId { get; init; }
    public required string Title { get; init; }
    public string Slug { get; init; } = string.Empty;
    public int Position { get; init; }
    public bool IsActive { get; init; } = true;
    public bool IsDeleted { get; init; }
    public DateTime ChangedAt { get; init; }
}
