using IchiEShop.Catalog.Application.Common;
using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Domain;
using IchiEShop.Catalog.Application.Services;
using IchiEShop.Catalog.Test.TestSupport;

namespace IchiEShop.Catalog.Test.Services;

/// <summary>Danh mục (Catalog service, microservice G4). Nhà cung cấp ở Inventory service — xem IchiEShop.Inventory.Test.</summary>
public class CategoryServiceTests
{
    private static SaveCategoryDto Cat(string slug = "figure", string title = "Figure") => new()
    {
        Title = title, Slug = slug, Code = slug, Icon = "fa-child", Position = 2, IsActive = true
    };

    private static Product SeedProduct(CatalogTestDb ctx, int categoryId, int? supplierId = null, bool deleted = false)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new Product
        {
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid,
            CategoryId = categoryId, SupplierId = supplierId, Price = 1000m, StockQuantity = 1,
            IsDeleted = deleted, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Set<Product>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    // ───────────── Category ─────────────

    [Fact]
    public async Task Category_Create_ThenGetAll_ReturnsIt()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow, new RecordingEvents());

        var created = await svc.CreateAsync(Cat());

        Assert.True(created.Id > 0);
        var all = await svc.GetAllAsync();
        Assert.Contains(all, c => c.Slug == "figure" && c.ProductCount == 0);
    }

    [Fact]
    public async Task Category_Create_DuplicateSlug_Throws()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow, new RecordingEvents());
        await svc.CreateAsync(Cat());

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(Cat(title: "Other")));
    }

    [Fact]
    public async Task Category_Update_DuplicateSlugOfAnother_Throws_SameSlugOfSelf_Ok()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow, new RecordingEvents());
        var a = await svc.CreateAsync(Cat("a", "A"));
        await svc.CreateAsync(Cat("b", "B"));

        await Assert.ThrowsAsync<BusinessException>(() => svc.UpdateAsync(a.Id, Cat("b", "A2")));

        var updated = await svc.UpdateAsync(a.Id, Cat("a", "A renamed"));
        Assert.Equal("A renamed", updated!.Title);
    }

    [Fact]
    public async Task Category_Update_Missing_ReturnsNull()
    {
        var (_, uow) = TestUnitOfWork.Create();
        Assert.Null(await new CategoryService(uow, new RecordingEvents()).UpdateAsync(999, Cat()));
    }

    [Fact]
    public async Task Category_GetAll_CountsOnlyVisibleProducts()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow, new RecordingEvents());
        var c = await svc.CreateAsync(Cat());
        SeedProduct(ctx, c.Id);
        SeedProduct(ctx, c.Id);
        SeedProduct(ctx, c.Id, deleted: true);

        var all = await svc.GetAllAsync();

        Assert.Equal(2, all.Single(x => x.Id == c.Id).ProductCount);
    }

    [Fact]
    public async Task Category_Delete_WithProducts_Throws_EvenIfSoftDeleted()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow, new RecordingEvents());
        var c = await svc.CreateAsync(Cat());
        SeedProduct(ctx, c.Id, deleted: true);

        await Assert.ThrowsAsync<BusinessException>(() => svc.DeleteAsync(c.Id));
    }

    [Fact]
    public async Task Category_Delete_Empty_ReturnsTrue_Missing_ReturnsFalse()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow, new RecordingEvents());
        var c = await svc.CreateAsync(Cat());

        Assert.True(await svc.DeleteAsync(c.Id));
        Assert.False(await svc.DeleteAsync(c.Id));
    }
}
