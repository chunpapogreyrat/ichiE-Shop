using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface ISupplierService
{
    Task<IReadOnlyList<SupplierDto>> GetAllAsync();
    Task<SupplierDto?> GetByIdAsync(int id);
    Task<SupplierDto> CreateAsync(SaveSupplierDto dto);
    Task<SupplierDto?> UpdateAsync(int id, SaveSupplierDto dto);
    Task<bool> DeleteAsync(int id);
}
