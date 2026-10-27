using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Domain;

namespace IchiEShop.Catalog.Application.Interfaces;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPagedAsync(ProductQueryParams query);
    Task<ProductFacetsDto> GetFacetsAsync();
    Task<ProductDetailDto?> GetDetailAsync(int id);
    Task<ProductDto> CreateAsync(CreateProductDto dto);
    Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto);
    Task<bool> SoftDeleteAsync(int id);

    // ---- Ảnh sản phẩm (Sprint B4) ----
    Task<IReadOnlyList<ProductImageDto>> GetImagesAsync(int productId);
    Task<ProductImageDto> AddImageAsync(int productId, Stream content, string contentType, long sizeBytes);
    Task DeleteImageAsync(int productId, int imageId);
    Task SetPrimaryImageAsync(int productId, int imageId);

    // ---- Biến thể hàng mới (Phiên bản × Màu) ----
    Task<IReadOnlyList<ProductVariantDto>> GetVariantsAsync(int productId, bool includeInactive);
    Task<ProductVariantDto> AddVariantAsync(int productId, UpsertProductVariantDto dto);
    Task<ProductVariantDto?> UpdateVariantAsync(int productId, int variantId, UpsertProductVariantDto dto);
    Task<bool> DeleteVariantAsync(int productId, int variantId);

    /// <summary>
    /// Bản sao tồn kho (G3): Inventory báo tồn của một sản phẩm vừa đổi → cập nhật StockQuantity của sản phẩm và biến thể.
    /// Chỉ áp khi <paramref name="version"/> mới hơn bản đang có.
    /// </summary>
    Task ApplyStockAsync(int productId, int quantity, IReadOnlyDictionary<int, int> variantQuantities, long version);

    /// <summary>Phát lại thông tin MỌI sản phẩm cho Inventory (cài mới / đồng bộ lại). Trả số sản phẩm đã phát.</summary>
    Task<int> PublishCatalogSnapshotAsync();

    /// <summary>Lượt bán đổi ở Core (đặt / hủy đơn) — cộng dồn, không cho âm.</summary>
    Task ApplySalesAsync(IReadOnlyDictionary<int, int> quantityDeltaByProduct);

    /// <summary>Đánh giá được thêm / ẩn / hiện ở Core — cập nhật điểm trung bình kiểu cộng dồn.</summary>
    Task ApplyRatingAsync(int productId, int rating, int countDelta);
}
