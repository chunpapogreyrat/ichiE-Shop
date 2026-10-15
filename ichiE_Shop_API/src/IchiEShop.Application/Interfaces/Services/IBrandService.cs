using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IBrandService
{
    Task<IReadOnlyList<BrandDto>> GetAllAsync();
    Task<BrandDto?> GetByIdAsync(int id);
    Task<BrandDto> CreateAsync(SaveBrandDto dto);
    Task<BrandDto?> UpdateAsync(int id, SaveBrandDto dto);
    /// <summary>Không xóa được khi còn sản phẩm (kể cả đã xóa mềm) — tạm ẩn thay vì xóa.</summary>
    Task<bool> DeleteAsync(int id);
}
