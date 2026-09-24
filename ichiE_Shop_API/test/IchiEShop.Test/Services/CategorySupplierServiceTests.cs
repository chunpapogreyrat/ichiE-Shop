using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class CategorySupplierServiceTests
{
    private static SaveCategoryDto Cat(string slug = "figure", string title = "Figure") => new()
    {
        Title = title, Slug = slug, Code = slug, Icon = "fa-child", Position = 2, IsActive = true
    };

    private static SaveSupplierDto Sup(string name = "Bandai", string? status = null) => new()
    {
        Name = name, ContactGroup = "Gunpla", Country = "Nhật Bản", Status = status
    };

    private static Product SeedProduct(TestDbContext ctx, int categoryId, int? supplierId = null, bool deleted = false)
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
        var svc = new CategoryService(uow);

        var created = await svc.CreateAsync(Cat());

        Assert.True(created.Id > 0);
        var all = await svc.GetAllAsync();
        Assert.Contains(all, c => c.Slug == "figure" && c.ProductCount == 0);
    }

    [Fact]
    public async Task Category_Create_DuplicateSlug_Throws()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow);
        await svc.CreateAsync(Cat());

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(Cat(title: "Other")));
    }

    [Fact]
    public async Task Category_Update_DuplicateSlugOfAnother_Throws_SameSlugOfSelf_Ok()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow);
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
        Assert.Null(await new CategoryService(uow).UpdateAsync(999, Cat()));
    }

    [Fact]
    public async Task Category_GetAll_CountsOnlyVisibleProducts()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow);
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
        var svc = new CategoryService(uow);
        var c = await svc.CreateAsync(Cat());
        SeedProduct(ctx, c.Id, deleted: true);

        await Assert.ThrowsAsync<BusinessException>(() => svc.DeleteAsync(c.Id));
    }

    [Fact]
    public async Task Category_Delete_Empty_ReturnsTrue_Missing_ReturnsFalse()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new CategoryService(uow);
        var c = await svc.CreateAsync(Cat());

        Assert.True(await svc.DeleteAsync(c.Id));
        Assert.False(await svc.DeleteAsync(c.Id));
    }

    // ───────────── Supplier ─────────────

    [Fact]
    public async Task Supplier_Create_DefaultsStatus_AndPersists()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new SupplierService(uow);

        var created = await svc.CreateAsync(Sup());

        Assert.Equal("Đang nhập", created.Status);
        Assert.Single(await svc.GetAllAsync());
    }

    [Fact]
    public async Task Supplier_Create_InvalidStatus_Throws()
    {
        var (_, uow) = TestUnitOfWork.Create();
        await Assert.ThrowsAsync<BusinessException>(() => new SupplierService(uow).CreateAsync(Sup(status: "Whatever")));
    }

    [Fact]
    public async Task Supplier_Create_DuplicateName_Throws()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new SupplierService(uow);
        await svc.CreateAsync(Sup());

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(Sup()));
    }

    [Fact]
    public async Task Supplier_Update_ChangesFields()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new SupplierService(uow);
        var s = await svc.CreateAsync(Sup());

        var dto = Sup("Bandai Namco", "Tạm dừng");
        dto.Email = "a@b.vn";
        var updated = await svc.UpdateAsync(s.Id, dto);

        Assert.Equal("Bandai Namco", updated!.Name);
        Assert.Equal("Tạm dừng", updated.Status);
        Assert.Equal("a@b.vn", updated.Email);
    }

    [Fact]
    public async Task Supplier_Delete_WithProducts_Throws_Otherwise_True()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var cat = await new CategoryService(uow).CreateAsync(Cat());
        var svc = new SupplierService(uow);
        var used = await svc.CreateAsync(Sup("Used"));
        var free = await svc.CreateAsync(Sup("Free"));
        SeedProduct(ctx, cat.Id, used.Id);

        await Assert.ThrowsAsync<BusinessException>(() => svc.DeleteAsync(used.Id));
        Assert.True(await svc.DeleteAsync(free.Id));
        Assert.False(await svc.DeleteAsync(free.Id));
    }
}
