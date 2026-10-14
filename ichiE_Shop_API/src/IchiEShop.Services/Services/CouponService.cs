using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class CouponService : ICouponService
{
    private static readonly string[] AllowedTypes = { "Amount", "Percent" };
    private static readonly string[] AllowedStatuses = { "Active", "Paused" };

    private readonly IUnitOfWork _uow;
    public CouponService(IUnitOfWork uow) => _uow = uow;

    private static string NormalizeType(string t) =>
        AllowedTypes.FirstOrDefault(x => x.Equals(t, StringComparison.OrdinalIgnoreCase))
        ?? throw new BusinessException("Loại giảm giá không hợp lệ.");

    private static string NormalizeStatus(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "Active";
        return AllowedStatuses.FirstOrDefault(x => x.Equals(s, StringComparison.OrdinalIgnoreCase))
            ?? throw new BusinessException("Trạng thái không hợp lệ.");
    }

    private static void ValidateValue(string type, decimal value)
    {
        if (value <= 0)
            throw new BusinessException("Giá trị giảm phải lớn hơn 0.");
        if (type == "Percent" && value > 100)
            throw new BusinessException("Giảm theo phần trăm không được quá 100%.");
    }

    public async Task<IReadOnlyList<CouponDto>> GetAllAsync()
    {
        var list = await _uow.Repository<Coupon>().Entities.AsNoTracking()
            .OrderByDescending(c => c.Id).ToListAsync();
        return list.Select(c => c.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<AvailableCouponDto>> GetAvailableAsync()
    {
        var today = DateTime.UtcNow.Date;
        var list = await _uow.Repository<Coupon>().Entities.AsNoTracking()
            .Where(c => c.Status == "Active"
                        && (c.ExpiryDate == null || c.ExpiryDate.Value >= today)
                        && (c.UsageLimit == null || c.UsedCount < c.UsageLimit))
            .OrderBy(c => c.MinOrderAmount).ThenBy(c => c.Code)
            .ToListAsync();

        return list.Select(c => new AvailableCouponDto
        {
            Code = c.Code,
            Description = c.Description,
            DiscountType = c.DiscountType,
            DiscountValue = c.DiscountValue,
            MinOrderAmount = c.MinOrderAmount,
            ExpiryDate = c.ExpiryDate
        }).ToList();
    }

    public async Task<CouponDto?> GetByIdAsync(int id)
    {
        var c = await _uow.Repository<Coupon>().Entities.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return c?.ToDto();
    }

    public async Task<CouponDto> CreateAsync(CreateCouponDto dto)
    {
        var type = NormalizeType(dto.DiscountType);
        ValidateValue(type, dto.DiscountValue);
        var status = NormalizeStatus(dto.Status);
        var code = dto.Code.Trim();

        if (await _uow.Repository<Coupon>().Entities.AnyAsync(c => c.Code == code))
            throw new BusinessException("Mã coupon đã tồn tại.");

        var entity = dto.ToEntity();
        entity.DiscountType = type;
        entity.Status = status;
        entity.Code = code;
        entity.CreatedAt = DateTime.UtcNow;
        entity.UsedCount = 0;

        await _uow.Repository<Coupon>().InsertAsync(entity);
        return entity.ToDto();
    }

    public async Task<CouponDto?> UpdateAsync(int id, UpdateCouponDto dto)
    {
        var type = NormalizeType(dto.DiscountType);
        ValidateValue(type, dto.DiscountValue);
        var status = NormalizeStatus(dto.Status);

        var entity = await _uow.Repository<Coupon>().Entities.FirstOrDefaultAsync(c => c.Id == id);
        if (entity is null) return null;

        var code = dto.Code.Trim();
        if (await _uow.Repository<Coupon>().Entities.AnyAsync(c => c.Code == code && c.Id != id))
            throw new BusinessException("Mã coupon đã tồn tại.");

        dto.ApplyTo(entity);
        entity.DiscountType = type;
        entity.Status = status;
        entity.Code = code;
        entity.UpdatedAt = DateTime.UtcNow;

        await _uow.SaveChangesAsync();
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _uow.Repository<Coupon>().Entities.FirstOrDefaultAsync(c => c.Id == id);
        if (entity is null) return false;

        if (await _uow.Repository<Order>().Entities.AnyAsync(o => o.CouponId == id))
            throw new BusinessException("Không thể xóa mã đã dùng trong đơn hàng. Hãy đổi trạng thái sang Tạm dừng.");

        await _uow.Repository<Coupon>().DeleteAsync(entity);
        return true;
    }

    public async Task<CouponValidationResult> ValidateAsync(string code, decimal subtotal)
    {
        var result = new CouponValidationResult { Code = code, Message = string.Empty };

        if (string.IsNullOrWhiteSpace(code))
        {
            result.Message = "Vui lòng nhập mã giảm giá.";
            return result;
        }

        var trimmed = code.Trim();
        var coupon = await _uow.Repository<Coupon>().Entities.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == trimmed);

        if (coupon is null) { result.Message = "Mã giảm giá không tồn tại."; return result; }
        if (coupon.Status != "Active") { result.Message = "Mã giảm giá không còn hiệu lực."; return result; }
        if (coupon.ExpiryDate is DateTime exp && exp.Date < DateTime.UtcNow.Date)
        { result.Message = "Mã giảm giá đã hết hạn."; return result; }
        if (coupon.UsageLimit is int limit && coupon.UsedCount >= limit)
        { result.Message = "Mã giảm giá đã hết lượt sử dụng."; return result; }
        if (subtotal < coupon.MinOrderAmount)
        { result.Message = $"Đơn tối thiểu {coupon.MinOrderAmount.ToString("N0", Money.Vi)}đ để dùng mã này."; return result; }

        decimal discount = coupon.DiscountType == "Percent"
            ? Math.Round(subtotal * coupon.DiscountValue / 100m, 0)
            : coupon.DiscountValue;
        if (discount > subtotal) discount = subtotal;

        result.Valid = true;
        result.Message = "Áp dụng mã thành công.";
        result.DiscountType = coupon.DiscountType;
        result.DiscountValue = coupon.DiscountValue;
        result.DiscountAmount = discount;
        return result;
    }
}
