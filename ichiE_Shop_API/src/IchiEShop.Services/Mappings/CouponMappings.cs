using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;

namespace IchiEShop.Services.Mappings;

public static class CouponMappings
{
    public static CouponDto ToDto(this Coupon c) => new()
    {
        Id = c.Id,
        Code = c.Code,
        Description = c.Description,
        DiscountType = c.DiscountType,
        DiscountValue = c.DiscountValue,
        MinOrderAmount = c.MinOrderAmount,
        UsageLimit = c.UsageLimit,
        UsedCount = c.UsedCount,
        ExpiryDate = c.ExpiryDate,
        Status = c.Status
    };

    public static Coupon ToEntity(this CreateCouponDto d) => new()
    {
        Code = d.Code.Trim(),
        Description = d.Description,
        DiscountType = d.DiscountType,
        DiscountValue = d.DiscountValue,
        MinOrderAmount = d.MinOrderAmount,
        UsageLimit = d.UsageLimit,
        ExpiryDate = d.ExpiryDate,
        Status = string.IsNullOrWhiteSpace(d.Status) ? "Active" : d.Status
    };

    public static void ApplyTo(this UpdateCouponDto d, Coupon c)
    {
        c.Code = d.Code.Trim();
        c.Description = d.Description;
        c.DiscountType = d.DiscountType;
        c.DiscountValue = d.DiscountValue;
        c.MinOrderAmount = d.MinOrderAmount;
        c.UsageLimit = d.UsageLimit;
        c.ExpiryDate = d.ExpiryDate;
        c.Status = string.IsNullOrWhiteSpace(d.Status) ? "Active" : d.Status;
    }
}
