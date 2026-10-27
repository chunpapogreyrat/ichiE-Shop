namespace IchiEShop.Contracts.Catalog;

/// <summary>
/// Phát mỗi khi sản phẩm / biến thể được tạo, sửa, xóa (G3: Core phát; G4: Catalog service phát). Mang đủ thông tin
/// Inventory cần để quản lý tồn: tên, SKU, nhà cung cấp, danh sách biến thể. Inventory chỉ GIỮ thông tin này, không sửa.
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
    /// Tồn ban đầu khi Inventory CHƯA có sản phẩm này (ô "Số lượng tồn kho" lúc tạo sản phẩm; hoặc tồn hiện có khi đồng bộ
    /// lần đầu). Inventory tạo phiếu "Nhập ban đầu"; sản phẩm đã có trong kho thì bỏ qua — tồn chỉ đổi qua màn Kho hàng.
    /// </summary>
    public int InitialStock { get; init; }

    public DateTime ChangedAt { get; init; }
}

public record CatalogVariant
{
    public required int VariantId { get; init; }
    public required string Label { get; init; }
    public string? Sku { get; init; }
    public bool IsActive { get; init; } = true;

    /// <summary>Như <see cref="ProductCatalogChanged.InitialStock"/>, cho biến thể Inventory chưa có.</summary>
    public int InitialStock { get; init; }
}
