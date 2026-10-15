using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Caching;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using Microsoft.Extensions.Caching.Memory;

namespace IchiEShop.Test.Services;

/// <summary>Sprint C4 (CNPM FR-10): nhập kho, điều chỉnh tồn kho có lịch sử.</summary>
public class InventoryServiceTests
{
    private static InventoryService Svc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow) =>
        new(uow, new DataCached(new MemoryCache(new MemoryCacheOptions())));

    private static Product SeedProduct(TestDbContext ctx, int stock = 10)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new Product
        {
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1, Price = 1m,
            StockQuantity = stock, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Set<Product>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static Supplier SeedSupplier(TestDbContext ctx)
    {
        var s = new Supplier { Name = "Bandai Namco VN" };
        ctx.Set<Supplier>().Add(s);
        ctx.SaveChanges();
        return s;
    }

    [Fact]
    public async Task Import_IncreasesStock_RecordsMovement()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, 10);
        var sup = SeedSupplier(ctx);

        var m = await Svc(uow).ImportAsync(new StockImportDto { ProductId = p.Id, Quantity = 5, SupplierId = sup.Id, UnitCost = 250_000m, Note = " HĐ 001 " }, "Admin (Admin)");

        Assert.Equal(15, ctx.Set<Product>().Single().StockQuantity);
        Assert.Equal(("Import", 5, 10, 15), (m.Type, m.Quantity, m.StockBefore, m.StockAfter));
        Assert.Equal("Bandai Namco VN", m.SupplierName);
        Assert.Equal("HĐ 001", m.Note);
        Assert.Equal("Admin (Admin)", m.CreatedBy);
    }

    [Fact]
    public async Task Adjust_SetsActualCount_NegativeDeltaRecorded_ReasonRequired()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, 10);
        var svc = Svc(uow);

        await Assert.ThrowsAsync<BusinessException>(() => svc.AdjustAsync(new StockAdjustDto { ProductId = p.Id, NewQuantity = 7, Reason = " " }, "A"));
        var m = await svc.AdjustAsync(new StockAdjustDto { ProductId = p.Id, NewQuantity = 7, Reason = "Hộp móp" }, "A");

        Assert.Equal(7, ctx.Set<Product>().Single().StockQuantity);
        Assert.Equal(-3, m.Quantity);
        await Assert.ThrowsAsync<BusinessException>(() => svc.AdjustAsync(new StockAdjustDto { ProductId = p.Id, NewQuantity = 7, Reason = "x" }, "A"));
    }

    [Fact]
    public async Task ProductWithVariants_RequiresVariant_AndProductStockIsSum()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, 0);
        ctx.Set<ProductVariant>().AddRange(
            new ProductVariant { ProductId = p.Id, Edition = "Standard", StockQuantity = 4, IsActive = true },
            new ProductVariant { ProductId = p.Id, Edition = "Limited", StockQuantity = 1, IsActive = true });
        ctx.SaveChanges();
        var limited = ctx.Set<ProductVariant>().Single(v => v.Edition == "Limited");
        var svc = Svc(uow);

        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = p.Id, Quantity = 2 }, "A"));
        var m = await svc.ImportAsync(new StockImportDto { ProductId = p.Id, VariantId = limited.Id, Quantity = 2 }, "A");

        Assert.Equal(3, ctx.Set<ProductVariant>().Single(v => v.Id == limited.Id).StockQuantity);
        Assert.Equal(7, ctx.Set<Product>().Single().StockQuantity);
        Assert.Equal("Limited", m.VariantName);
    }

    [Fact]
    public async Task UnknownProductOrSupplier_OrForeignVariant_Rejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var other = SeedProduct(ctx);
        ctx.Set<ProductVariant>().Add(new ProductVariant { ProductId = other.Id, Edition = "X", StockQuantity = 1, IsActive = true });
        ctx.SaveChanges();
        var foreign = ctx.Set<ProductVariant>().Single();
        var svc = Svc(uow);

        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = 9999, Quantity = 1 }, "A"));
        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = p.Id, Quantity = 1, SupplierId = 9999 }, "A"));
        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = p.Id, VariantId = foreign.Id, Quantity = 1 }, "A"));
        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = p.Id, Quantity = 0 }, "A"));
    }

    [Fact]
    public async Task Movements_NewestFirst_FilterByTypeAndProduct()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, 10);
        var q = SeedProduct(ctx, 10);
        var svc = Svc(uow);
        await svc.ImportAsync(new StockImportDto { ProductId = p.Id, Quantity = 1 }, "A");
        await svc.AdjustAsync(new StockAdjustDto { ProductId = p.Id, NewQuantity = 5, Reason = "kiểm kê" }, "A");
        await svc.ImportAsync(new StockImportDto { ProductId = q.Id, Quantity = 2 }, "A");

        var all = await svc.GetMovementsAsync(new StockMovementQuery());
        Assert.Equal(3, all.TotalItems);
        Assert.Single((await svc.GetMovementsAsync(new StockMovementQuery { Type = "Adjust" })).Items);
        Assert.Equal(2, (await svc.GetMovementsAsync(new StockMovementQuery { ProductId = p.Id })).TotalItems);
    }
}
