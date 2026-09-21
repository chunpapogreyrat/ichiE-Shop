using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface ICouponService
{
    Task<IReadOnlyList<CouponDto>> GetAllAsync();
    Task<CouponValidationResult> ValidateAsync(string code, decimal subtotal);
    Task<CouponDto?> GetByIdAsync(int id);
    Task<CouponDto> CreateAsync(CreateCouponDto dto);
    Task<CouponDto?> UpdateAsync(int id, UpdateCouponDto dto);
    Task<bool> DeleteAsync(int id);
}
