using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class CouponServiceTests
{
    // ───────────────────────── helpers ─────────────────────────

    private static Coupon SeedCoupon(IchiEShop.Test.TestSupport.TestDbContext ctx,
        string code = "TEST10",
        string discountType = "Percent",
        decimal discountValue = 10m,
        decimal minOrderAmount = 0m,
        string status = "Active",
        DateTime? expiryDate = null,
        int usageLimit = 0,
        int usedCount = 0)
    {
        var coupon = new Coupon
        {
            Code = code,
            DiscountType = discountType,
            DiscountValue = discountValue,
            MinOrderAmount = minOrderAmount,
            Status = status,
            ExpiryDate = expiryDate,
            UsageLimit = usageLimit == 0 ? null : usageLimit,
            UsedCount = usedCount,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
        ctx.Set<Coupon>().Add(coupon);
        ctx.SaveChanges();
        return coupon;
    }

    // ───────────────────────── ValidateAsync ─────────────────────

    [Fact]
    public async Task ValidateAsync_ValidPercent_ReturnsDiscount()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedCoupon(ctx, code: "PERCENT10", discountType: "Percent", discountValue: 10m, minOrderAmount: 0m, status: "Active");
        var svc = new CouponService(uow);

        var result = await svc.ValidateAsync("PERCENT10", 1_000_000m);

        Assert.True(result.Valid);
        Assert.Equal(100_000m, result.DiscountAmount);
    }

    [Fact]
    public async Task ValidateAsync_ValidAmount_ReturnsFixed()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedCoupon(ctx, code: "FIXED50K", discountType: "Amount", discountValue: 50_000m, minOrderAmount: 0m, status: "Active");
        var svc = new CouponService(uow);

        var result = await svc.ValidateAsync("FIXED50K", 500_000m);

        Assert.True(result.Valid);
        Assert.Equal(50_000m, result.DiscountAmount);
    }

    [Fact]
    public async Task ValidateAsync_NotExist_Invalid()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CouponService(uow);

        var result = await svc.ValidateAsync("NONEXISTENT", 500_000m);

        Assert.False(result.Valid);
        Assert.Contains("không tồn tại", result.Message);
    }

    [Fact]
    public async Task ValidateAsync_Paused_Invalid()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedCoupon(ctx, code: "PAUSED", status: "Paused");
        var svc = new CouponService(uow);

        var result = await svc.ValidateAsync("PAUSED", 500_000m);

        Assert.False(result.Valid);
        Assert.Contains("hiệu lực", result.Message);
    }

    [Fact]
    public async Task ValidateAsync_Expired_Invalid()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedCoupon(ctx, code: "EXPIRED", status: "Active", expiryDate: DateTime.UtcNow.AddDays(-1));
        var svc = new CouponService(uow);

        var result = await svc.ValidateAsync("EXPIRED", 500_000m);

        Assert.False(result.Valid);
        Assert.Contains("hết hạn", result.Message);
    }

    [Fact]
    public async Task ValidateAsync_UsageExceeded_Invalid()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedCoupon(ctx, code: "MAXUSED", status: "Active", usageLimit: 5, usedCount: 5);
        var svc = new CouponService(uow);

        var result = await svc.ValidateAsync("MAXUSED", 500_000m);

        Assert.False(result.Valid);
        Assert.Contains("hết lượt", result.Message);
    }

    [Fact]
    public async Task ValidateAsync_BelowMinOrder_Invalid()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedCoupon(ctx, code: "MINORDER", status: "Active", minOrderAmount: 500_000m);
        var svc = new CouponService(uow);

        var result = await svc.ValidateAsync("MINORDER", 100_000m);

        Assert.False(result.Valid);
        Assert.Contains("tối thiểu", result.Message);
        Assert.Contains("500.000đ", result.Message);   // luôn dấu chấm như giao diện, kể cả máy chủ đặt vùng en-US (R14)
    }

    // ───────────────────────── CreateAsync ─────────────────────

    [Fact]
    public async Task CreateAsync_Valid_InsertsAndReturnsDto()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var svc = new CouponService(uow);

        var dto = new CreateCouponDto
        {
            Code = "NEWCOUPON",
            DiscountType = "Percent",
            DiscountValue = 15m,
            MinOrderAmount = 100_000m,
            Status = "Active"
        };

        var result = await svc.CreateAsync(dto);

        Assert.Equal("NEWCOUPON", result.Code);
        Assert.Equal(1, ctx.Set<Coupon>().Count());
    }

    [Fact]
    public async Task CreateAsync_DuplicateCode_Throws()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedCoupon(ctx, code: "SALE");
        var svc = new CouponService(uow);

        var dto = new CreateCouponDto
        {
            Code = "SALE",
            DiscountType = "Percent",
            DiscountValue = 10m,
            MinOrderAmount = 0m,
            Status = "Active"
        };

        var ex = await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(dto));
        Assert.Contains("đã tồn tại", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_PercentOver100_Throws()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CouponService(uow);

        var dto = new CreateCouponDto
        {
            Code = "OVER100",
            DiscountType = "Percent",
            DiscountValue = 150m,
            MinOrderAmount = 0m,
            Status = "Active"
        };

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_InvalidType_Throws()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CouponService(uow);

        var dto = new CreateCouponDto
        {
            Code = "BADTYPE",
            DiscountType = "Xyz",
            DiscountValue = 10m,
            MinOrderAmount = 0m,
            Status = "Active"
        };

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(dto));
    }

    // ───────────────────────── DeleteAsync ─────────────────────

    [Fact]
    public async Task DeleteAsync_NotReferenced_ReturnsTrue()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var coupon = SeedCoupon(ctx, code: "DELETEME");
        var svc = new CouponService(uow);

        var result = await svc.DeleteAsync(coupon.Id);

        Assert.True(result);
        Assert.Equal(0, ctx.Set<Coupon>().Count());
    }

    [Fact]
    public async Task DeleteAsync_ReferencedByOrder_Throws()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var coupon = SeedCoupon(ctx, code: "INUSE");

        // Seed an order that references this coupon
        var order = new Order
        {
            OrderCode = "ORD-TEST-001",
            CouponId = coupon.Id,
            RecipientName = "Test Buyer",
            RecipientPhone = "0901234567",
            ShippingAddress = "123 Test Street",
            Subtotal = 0m,
            ShippingFee = 0m,
            DiscountAmount = 0m,
            GrandTotal = 0m,
            PaymentMethod = "COD",
            PaymentStatus = "Unpaid",
            OrderStatus = "Pending",
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
        ctx.Set<Order>().Add(order);
        ctx.SaveChanges();

        var svc = new CouponService(uow);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => svc.DeleteAsync(coupon.Id));
        Assert.Contains("Không thể xóa", ex.Message);
    }
}
