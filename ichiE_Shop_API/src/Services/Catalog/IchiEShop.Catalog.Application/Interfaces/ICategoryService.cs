using IchiEShop.Catalog.Application.DTOs;

namespace IchiEShop.Catalog.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync();
    Task<CategoryDto?> GetByIdAsync(int id);
    Task<CategoryDto> CreateAsync(SaveCategoryDto dto);
    Task<CategoryDto?> UpdateAsync(int id, SaveCategoryDto dto);
    Task<bool> DeleteAsync(int id);
}
