using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Entity.Models;

namespace IchiEShop.Application.Interfaces.Services;

public interface IProductService : IDataService<Product>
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
}
