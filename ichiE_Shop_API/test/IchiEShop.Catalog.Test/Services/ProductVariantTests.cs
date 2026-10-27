using IchiEShop.Catalog.Application.Common;
using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Domain;
using IchiEShop.Catalog.Application.Services;
using IchiEShop.Catalog.Test.TestSupport;

namespace IchiEShop.Catalog.Test.Services;

/// <summary>Biến thể sản phẩm (CNPM FR-09): hàng mới Phiên bản × Màu. Đặt hàng theo biến thể / hàng cũ (Chợ 2nd) nằm ở Core —
/// xem IchiEShop.Test/Services/OrderVariantTests.</summary>
public class ProductVariantTests
{
    private static ProductService ProductSvc(IchiEShop.Catalog.Infrastructure.Persistence.UnitOfWork uow) =>
        new(uow, new FakeFileStorage(), new RecordingEvents());

    private static Product SeedProduct(CatalogTestDb ctx, decimal price = 100_000m, decimal? sale = null, int stock = 10)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new Product
        {
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = price, SalePrice = sale, StockQuantity = stock, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Set<Product>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static UpsertProductVariantDto V(string? edition, string? color = null, int stock = 5, decimal? price = null, decimal? sale = null, bool active = true)
        => new() { Edition = edition, Color = color, StockQuantity = stock, Price = price, SalePrice = sale, IsActive = active };

    // ───────────── Quản lý biến thể ─────────────

    [Fact]
    public async Task AddVariant_ProductStockBecomesSumOfActiveVariants()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, stock: 99);
        var svc = ProductSvc(uow);

        await svc.AddVariantAsync(p.Id, V("Standard", stock: 4));
        await svc.AddVariantAsync(p.Id, V("Limited", "Đỏ", stock: 2));
        await svc.AddVariantAsync(p.Id, V("Hidden", stock: 7, active: false));

        Assert.Equal(6, ctx.Set<Product>().Single().StockQuantity);
    }

    [Fact]
    public async Task AddVariant_LabelAndEffectivePrice()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, price: 100_000m, sale: 90_000m);
        var svc = ProductSvc(uow);

        var plain = await svc.AddVariantAsync(p.Id, V("Standard"));
        var own = await svc.AddVariantAsync(p.Id, V("Limited", "Clear", price: 150_000m));
        var ownSale = await svc.AddVariantAsync(p.Id, V("Gold", price: 200_000m, sale: 180_000m));

        Assert.Equal("Limited · Clear", own.Label);
        Assert.Equal(90_000m, plain.EffectivePrice);      // theo giá khuyến mãi của sản phẩm
        Assert.Equal(100_000m, plain.OldPrice);
        Assert.Equal(150_000m, own.EffectivePrice);       // giá riêng, không giảm
        Assert.Null(own.OldPrice);
        Assert.Equal(180_000m, ownSale.EffectivePrice);
        Assert.Equal(200_000m, ownSale.OldPrice);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(" ", "  ")]
    public async Task AddVariant_NeedsEditionOrColor(string? edition, string? color)
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        await Assert.ThrowsAsync<BusinessException>(() => ProductSvc(uow).AddVariantAsync(p.Id, V(edition, color)));
    }

    [Fact]
    public async Task AddVariant_DuplicateLabel_Rejected_CaseInsensitive()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var svc = ProductSvc(uow);
        await svc.AddVariantAsync(p.Id, V("Limited", "Đỏ"));

        await Assert.ThrowsAsync<BusinessException>(() => svc.AddVariantAsync(p.Id, V("limited", "đỏ")));
    }

    [Fact]
    public async Task AddVariant_SaleNotBelowBase_Rejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, price: 100_000m);
        await Assert.ThrowsAsync<BusinessException>(() => ProductSvc(uow).AddVariantAsync(p.Id, V("X", sale: 100_000m)));
    }

    [Fact]
    /// <summary>Tồn ban đầu của biến thể mới được nhận; sửa biến thể KHÔNG đổi tồn (tồn đổi ở Kho hàng — Inventory, G3).</summary>
    public async Task UpdateAndDeleteVariant_RecalculateStock()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var svc = ProductSvc(uow);
        var a = await svc.AddVariantAsync(p.Id, V("A", stock: 3));
        var b = await svc.AddVariantAsync(p.Id, V("B", stock: 4));
        Assert.Equal(7, ctx.Set<Product>().Single().StockQuantity);

        await svc.UpdateVariantAsync(p.Id, a.Id, V("A", stock: 10));
        Assert.Equal(3, ctx.Set<ProductVariant>().Single(x => x.Id == a.Id).StockQuantity);
        Assert.Equal(7, ctx.Set<Product>().Single().StockQuantity);

        Assert.True(await svc.DeleteVariantAsync(p.Id, b.Id));
        Assert.Equal(3, ctx.Set<Product>().Single().StockQuantity);
        Assert.False(await svc.DeleteVariantAsync(p.Id, b.Id));
    }

    [Fact]
    public async Task GetDetail_OnlyActiveVariants()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var svc = ProductSvc(uow);
        await svc.AddVariantAsync(p.Id, V("On"));
        await svc.AddVariantAsync(p.Id, V("Off", active: false));

        var d = await svc.GetDetailAsync(p.Id);

        Assert.Equal(new[] { "On" }, d!.Variants.Select(v => v.Label).ToArray());
    }

    [Fact]
    public void VariantPricing_Label_SkipsEmptyParts() =>
        Assert.Equal("Đỏ", VariantPricing.Label("  ", "Đỏ"));
}
