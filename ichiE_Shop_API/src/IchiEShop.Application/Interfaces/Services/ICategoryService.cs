using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync();
    Task<CategoryDto?> GetByIdAsync(int id);
    Task<CategoryDto> CreateAsync(SaveCategoryDto dto);
    Task<CategoryDto?> UpdateAsync(int id, SaveCategoryDto dto);
    Task<bool> DeleteAsync(int id);
}
