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
}
