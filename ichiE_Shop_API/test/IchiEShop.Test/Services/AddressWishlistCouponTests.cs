using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class AddressWishlistCouponTests
{
    private static SaveAddressDto Addr(string name = "An", bool isDefault = false) => new()
    {
        RecipientName = name, Phone = "0909123456", Province = "TP. Hồ Chí Minh", District = "Quận 1",
        AddressLine = "1 Test", IsDefault = isDefault
    };

    private static CatalogProduct SeedProduct(TestDbContext ctx, bool deleted = false)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(),
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1, Price = 1000m, StockQuantity = 5,
            IsDeleted = deleted, RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    // ───────────── Address ─────────────

    [Fact]
    public async Task Address_First_IsDefault_NewDefaultReplacesOld_ListDefaultFirst()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new AddressService(uow);

        var a = await svc.CreateAsync("u1", Addr("A"));
        Assert.True(a.IsDefault);                          // địa chỉ đầu tiên tự là mặc định
        var b = await svc.CreateAsync("u1", Addr("B"));
        Assert.False(b.IsDefault);
        var c = await svc.CreateAsync("u1", Addr("C", isDefault: true));
        Assert.True(c.IsDefault);

        var list = await svc.GetByUserAsync("u1");
        Assert.Single(list, x => x.IsDefault);
        Assert.Equal("C", list[0].RecipientName);          // mặc định lên đầu
    }

    [Fact]
    public async Task Address_UsersAreIsolated_CannotUpdateDeleteOrSetDefaultOthers()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new AddressService(uow);
        var mine = await svc.CreateAsync("owner", Addr());

        Assert.Null(await svc.UpdateAsync("intruder", mine.Id, Addr("Hacked")));
        Assert.Null(await svc.SetDefaultAsync("intruder", mine.Id));
        Assert.False(await svc.DeleteAsync("intruder", mine.Id));
        Assert.Empty(await svc.GetByUserAsync("intruder"));
        Assert.Equal("An", (await svc.GetByUserAsync("owner")).Single().RecipientName);
    }

    [Fact]
    public async Task Address_DeleteDefault_PromotesNewestRemaining()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new AddressService(uow);
        var a = await svc.CreateAsync("u1", Addr("A"));                 // default
        await svc.CreateAsync("u1", Addr("B"));
        var c = await svc.CreateAsync("u1", Addr("C"));

        Assert.True(await svc.DeleteAsync("u1", a.Id));

        var list = await svc.GetByUserAsync("u1");
        Assert.Equal(2, list.Count);
        Assert.Equal(c.Id, list.Single(x => x.IsDefault).Id);
    }

    [Fact]
    public async Task Address_SetDefault_And_UpdateKeepsSingleDefault()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new AddressService(uow);
        await svc.CreateAsync("u1", Addr("A"));
        var b = await svc.CreateAsync("u1", Addr("B"));

        await svc.SetDefaultAsync("u1", b.Id);
        Assert.Equal(b.Id, (await svc.GetByUserAsync("u1")).Single(x => x.IsDefault).Id);

        var a = (await svc.GetByUserAsync("u1")).Single(x => !x.IsDefault);
        await svc.UpdateAsync("u1", a.Id, Addr("A2", isDefault: true));
        var list = await svc.GetByUserAsync("u1");
        Assert.Single(list, x => x.IsDefault);
        Assert.Equal("A2", list.Single(x => x.IsDefault).RecipientName);
    }

    [Fact]
    public async Task Address_Create_ExceedingLimit_Throws()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new AddressService(uow);
        for (var i = 0; i < AddressService.MaxAddressesPerUser; i++) await svc.CreateAsync("u1", Addr("A" + i));

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("u1", Addr("Over")));
        Assert.Empty(await svc.GetByUserAsync("u2"));   // giới hạn tính theo từng user
    }

    // ───────────── Wishlist ─────────────

    [Fact]
    public async Task Wishlist_Add_IsIdempotent_Remove_And_Isolation()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var svc = new WishlistService(uow);

        await svc.AddAsync("u1", p.Id);
        await svc.AddAsync("u1", p.Id);                     // lần 2 không tạo trùng / không lỗi
        Assert.Equal(new[] { p.Id }, await svc.GetProductIdsAsync("u1"));
        Assert.Empty(await svc.GetProductIdsAsync("u2"));

        Assert.False(await svc.RemoveAsync("u2", p.Id));    // người khác không xóa được
        Assert.True(await svc.RemoveAsync("u1", p.Id));
        Assert.False(await svc.RemoveAsync("u1", p.Id));
        Assert.Empty(await svc.GetProductIdsAsync("u1"));
    }

    [Fact]
    public async Task Wishlist_Add_UnknownProduct_Throws()
    {
        var (_, uow) = TestUnitOfWork.Create();
        await Assert.ThrowsAsync<BusinessException>(() => new WishlistService(uow).AddAsync("u1", 9999));
    }

    [Fact]
    public async Task Wishlist_GetProducts_NewestFirst_AndSkipsSoftDeleted()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p1 = SeedProduct(ctx);
        var p2 = SeedProduct(ctx);
        var gone = SeedProduct(ctx);
        var svc = new WishlistService(uow);
        await svc.AddAsync("u1", p1.Id);
        await Task.Delay(5);
        await svc.AddAsync("u1", gone.Id);
        await Task.Delay(5);
        await svc.AddAsync("u1", p2.Id);
        gone.IsDeleted = true;
        ctx.SaveChanges();

        var products = await svc.GetProductsAsync("u1");

        Assert.Equal(new[] { p2.Id, p1.Id }, products.Select(p => p.Id).ToArray());
        Assert.Equal(new[] { p1.Id, p2.Id }.OrderBy(x => x), (await svc.GetProductIdsAsync("u1")).OrderBy(x => x));
    }

    // ───────────── Coupon available ─────────────

    private static void SeedCoupon(TestDbContext ctx, string code, string status = "Active", DateTime? expiry = null,
        int? limit = null, int used = 0, decimal min = 0m)
    {
        ctx.Set<Coupon>().Add(new Coupon
        {
            Code = code, DiscountType = "Amount", DiscountValue = 10_000m, MinOrderAmount = min, Status = status,
            ExpiryDate = expiry, UsageLimit = limit, UsedCount = used, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        });
        ctx.SaveChanges();
    }

    [Fact]
    public async Task Coupon_GetAvailable_FiltersInactiveExpiredAndExhausted()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedCoupon(ctx, "OK-NOEXP");
        SeedCoupon(ctx, "OK-TODAY", expiry: DateTime.UtcNow.Date);              // hết hạn cuối ngày hôm nay vẫn dùng được
        SeedCoupon(ctx, "OK-LIMIT", limit: 5, used: 4, min: 300_000m);
        SeedCoupon(ctx, "PAUSED", status: "Paused");
        SeedCoupon(ctx, "EXPIRED", expiry: DateTime.UtcNow.Date.AddDays(-1));
        SeedCoupon(ctx, "FULL", limit: 5, used: 5);

        var result = await new CouponService(uow).GetAvailableAsync();

        Assert.Equal(new[] { "OK-NOEXP", "OK-TODAY", "OK-LIMIT" }, result.Select(c => c.Code).ToArray());   // sắp theo đơn tối thiểu rồi mã
    }
}
