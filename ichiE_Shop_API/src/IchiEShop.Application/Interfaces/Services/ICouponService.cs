using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface ICouponService
{
    Task<IReadOnlyList<CouponDto>> GetAllAsync();
    Task<CouponValidationResult> ValidateAsync(string code, decimal subtotal);
    /// <summary>Voucher Active, chưa hết hạn, còn lượt — cùng điều kiện với ValidateAsync (không xét đơn tối thiểu).</summary>
    Task<IReadOnlyList<AvailableCouponDto>> GetAvailableAsync();
    Task<CouponDto?> GetByIdAsync(int id);
    Task<CouponDto> CreateAsync(CreateCouponDto dto);
    Task<CouponDto?> UpdateAsync(int id, UpdateCouponDto dto);
    Task<bool> DeleteAsync(int id);
}
