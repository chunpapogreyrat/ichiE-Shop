using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IBrandService
{
    Task<IReadOnlyList<BrandDto>> GetAllAsync();
    Task<BrandDto?> GetByIdAsync(int id);
}
