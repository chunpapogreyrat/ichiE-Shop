using IchiEShop.Catalog.Application.DTOs;

namespace IchiEShop.Catalog.Application.Interfaces;

public interface IBrandService
{
    Task<IReadOnlyList<BrandDto>> GetAllAsync();
    Task<BrandDto?> GetByIdAsync(int id);
    Task<BrandDto> CreateAsync(SaveBrandDto dto);
    Task<BrandDto?> UpdateAsync(int id, SaveBrandDto dto);
    /// <summary>Không xóa được khi còn sản phẩm (kể cả đã xóa mềm) — tạm ẩn thay vì xóa.</summary>
    Task<bool> DeleteAsync(int id);
}
