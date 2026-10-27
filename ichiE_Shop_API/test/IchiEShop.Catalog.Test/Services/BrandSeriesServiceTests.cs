using IchiEShop.Catalog.Application.Common;
using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Domain;
using IchiEShop.Catalog.Application.Services;
using IchiEShop.Catalog.Test.TestSupport;

namespace IchiEShop.Catalog.Test.Services;

/// <summary>Sprint C1 (CNPM FR-09): CRUD Thương hiệu và Series ở admin.</summary>
public class BrandSeriesServiceTests
{
    private static Product SeedProduct(CatalogTestDb ctx, int? brandId = null, int? seriesId = null, bool deleted = false)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new Product
        {
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1, Price = 1m, BrandId = brandId,
            SeriesId = seriesId, IsDeleted = deleted, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Set<Product>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    [Fact]
    public async Task Brand_Create_Update_ListWithProductCount()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var svc = new BrandService(uow);

        var b = await svc.CreateAsync(new SaveBrandDto { Name = "  Bandai ", Slug = "bandai", Position = 2, IsActive = false });
        SeedProduct(ctx, brandId: b.Id);
        SeedProduct(ctx, brandId: b.Id);
        var updated = await svc.UpdateAsync(b.Id, new SaveBrandDto { Name = "Bandai Spirits", Slug = "bandai-spirits", Logo = "assets/x.png", Position = 1, IsActive = true });

        var list = await svc.GetAllAsync();
        Assert.Equal("Bandai", b.Name);            // cắt khoảng trắng
        Assert.False(b.IsActive);
        Assert.Equal("bandai-spirits", updated!.Slug);
        Assert.Equal(2, list.Single().ProductCount);
    }

    [Fact]
    public async Task Brand_DuplicateSlug_Rejected()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new BrandService(uow);
        var a = await svc.CreateAsync(new SaveBrandDto { Name = "A", Slug = "a" });
        var b = await svc.CreateAsync(new SaveBrandDto { Name = "B", Slug = "b" });

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(new SaveBrandDto { Name = "A2", Slug = "a" }));
        await Assert.ThrowsAsync<BusinessException>(() => svc.UpdateAsync(b.Id, new SaveBrandDto { Name = "B", Slug = "a" }));
        Assert.NotNull(await svc.UpdateAsync(a.Id, new SaveBrandDto { Name = "A", Slug = "a" }));   // giữ nguyên slug của chính nó
    }

    [Fact]
    public async Task Brand_Delete_BlockedWhileProductsExist_IncludingSoftDeleted()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var svc = new BrandService(uow);
        var used = await svc.CreateAsync(new SaveBrandDto { Name = "Used", Slug = "used" });
        var free = await svc.CreateAsync(new SaveBrandDto { Name = "Free", Slug = "free" });
        SeedProduct(ctx, brandId: used.Id, deleted: true);

        await Assert.ThrowsAsync<BusinessException>(() => svc.DeleteAsync(used.Id));
        Assert.True(await svc.DeleteAsync(free.Id));
        Assert.False(await svc.DeleteAsync(free.Id));
    }

    [Fact]
    public async Task Series_Create_Update_Delete()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var svc = new SeriesService(uow);

        var s = await svc.CreateAsync(new SaveSeriesDto { Name = "Gundam", Slug = "gundam", Icon = "assets/i.png" });
        var other = await svc.CreateAsync(new SaveSeriesDto { Name = "Kamen Rider", Slug = "kamen-rider" });
        SeedProduct(ctx, seriesId: s.Id);

        var u = await svc.UpdateAsync(other.Id, new SaveSeriesDto { Name = "Kamen Rider", Slug = "kamen-rider", IsActive = false });
        Assert.False(u!.IsActive);
        Assert.Equal(1, (await svc.GetAllAsync()).Single(x => x.Id == s.Id).ProductCount);
        await Assert.ThrowsAsync<BusinessException>(() => svc.DeleteAsync(s.Id));
        Assert.True(await svc.DeleteAsync(other.Id));
    }
}
