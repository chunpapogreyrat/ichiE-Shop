using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Caching;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using Microsoft.Extensions.Caching.Memory;

namespace IchiEShop.Test.Services;

/// <summary>Biến thể sản phẩm (CNPM FR-09): hàng mới Phiên bản × Màu + hàng cũ = món Chợ 2nd gắn với sản phẩm.</summary>
public class ProductVariantTests
{
    private static ProductService ProductSvc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow) =>
        new(uow, new DataCached(new MemoryCache(new MemoryCacheOptions())), new FakeFileStorage(), new RecordingEvents());

    private static OrderService OrderSvc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow) => new(uow, new CouponService(uow), new RecordingEvents());

    private static Product SeedProduct(TestDbContext ctx, decimal price = 100_000m, decimal? sale = null, int stock = 10)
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

    private static ConsignmentItem SeedUsed(TestDbContext ctx, string slug, decimal price = 50_000m, string status = "Selling")
    {
        var c = new ConsignmentItem
        {
            Name = "Used", Condition = "like-new", ConditionLabel = "Như mới", UsedPrice = price,
            BaseProductSlug = slug, Status = status, CreatedAt = DateTime.UtcNow
        };
        ctx.Set<ConsignmentItem>().Add(c);
        ctx.SaveChanges();
        return c;
    }

    private static UpsertProductVariantDto V(string? edition, string? color = null, int stock = 5, decimal? price = null, decimal? sale = null, bool active = true)
        => new() { Edition = edition, Color = color, StockQuantity = stock, Price = price, SalePrice = sale, IsActive = active };

    private static Task<OrderDto> Place(OrderService svc, int productId, int qty, int? variantId = null, int? usedId = null)
        => svc.CreateAsync(new CreateOrderDto
        {
            UserId = "u1", RecipientName = "T", RecipientPhone = "0900000000", ShippingAddress = "A",
            Items = new List<CreateOrderItemDto> { new() { ProductId = productId, Quantity = qty, VariantId = variantId, ConsignmentItemId = usedId } }
        });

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
    public async Task GetDetail_OnlyActiveVariants_AndSellingUsedItemsOfThisProduct()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var other = SeedProduct(ctx);
        var svc = ProductSvc(uow);
        await svc.AddVariantAsync(p.Id, V("On"));
        await svc.AddVariantAsync(p.Id, V("Off", active: false));
        SeedUsed(ctx, p.Slug, 70_000m);
        SeedUsed(ctx, p.Slug, 60_000m);
        SeedUsed(ctx, p.Slug, status: "Sold");
        SeedUsed(ctx, other.Slug);

        var d = await svc.GetDetailAsync(p.Id);

        Assert.Equal(new[] { "On" }, d!.Variants.Select(v => v.Label).ToArray());
        Assert.Equal(new[] { 60_000m, 70_000m }, d.UsedOptions.Select(u => u.Price).ToArray());   // rẻ nhất lên đầu
    }

    // ───────────── Đặt hàng theo biến thể ─────────────

    [Fact]
    public async Task Order_WithVariant_UsesVariantPrice_AsksInventoryForVariant_SnapshotsName()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var v = await ProductSvc(uow).AddVariantAsync(p.Id, V("Limited", "Clear", stock: 5, price: 150_000m));

        var events = new RecordingEvents();
        var order = await Place(new OrderService(uow, new CouponService(uow), events), p.Id, 2, v.Id);

        var item = order.Items.Single();
        Assert.Equal(150_000m, item.UnitPrice);
        Assert.Equal("Limited · Clear", item.VariantName);
        Assert.Equal(v.Id, item.VariantId);
        // Tồn do Inventory trừ (saga, microservice G3): Core chỉ yêu cầu giữ đúng biến thể.
        var line = events.Of<IchiEShop.Contracts.Ordering.OrderPlaced>().Single().Lines.Single();
        Assert.Equal((p.Id, (int?)v.Id, 2), (line.ProductId, line.VariantId, line.Quantity));
        Assert.Equal(5, ctx.Set<ProductVariant>().Single().StockQuantity);
    }

    [Fact]
    public async Task Order_ProductHasVariants_ButNoneChosen_Rejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        await ProductSvc(uow).AddVariantAsync(p.Id, V("Standard"));

        await Assert.ThrowsAsync<BusinessException>(() => Place(OrderSvc(uow), p.Id, 1));
    }

    [Fact]
    public async Task Order_VariantOutOfStock_Rejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var v = await ProductSvc(uow).AddVariantAsync(p.Id, V("Limited", stock: 1));

        await Assert.ThrowsAsync<BusinessException>(() => Place(OrderSvc(uow), p.Id, 2, v.Id));
    }

    [Fact]
    public async Task Order_InactiveOrForeignVariant_Rejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var q = SeedProduct(ctx);
        var svc = ProductSvc(uow);
        var off = await svc.AddVariantAsync(p.Id, V("Off", active: false));
        await svc.AddVariantAsync(p.Id, V("On"));
        var foreign = await svc.AddVariantAsync(q.Id, V("Q"));

        await Assert.ThrowsAsync<BusinessException>(() => Place(OrderSvc(uow), p.Id, 1, off.Id));
        await Assert.ThrowsAsync<BusinessException>(() => Place(OrderSvc(uow), p.Id, 1, foreign.Id));
    }

    [Fact]
    public async Task CancelOrder_RestoresVariantStock()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var v = await ProductSvc(uow).AddVariantAsync(p.Id, V("Limited", stock: 5));
        var orders = OrderSvc(uow);
        var order = await Place(orders, p.Id, 2, v.Id);

        await orders.CancelByCustomerAsync(order.OrderCode, "u1", null);

        Assert.Equal(5, ctx.Set<ProductVariant>().Single().StockQuantity);
        Assert.Equal(5, ctx.Set<Product>().Single().StockQuantity);
    }

    // ───────────── Hàng cũ = món Chợ 2nd ─────────────

    [Fact]
    public async Task Order_UsedItem_UsesConsignmentPrice_MarksSold_DoesNotTouchNewStock()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, stock: 10);
        var used = SeedUsed(ctx, p.Slug, 45_000m);

        var order = await Place(OrderSvc(uow), p.Id, 1, usedId: used.Id);

        var item = order.Items.Single();
        Assert.Equal(45_000m, item.UnitPrice);
        Assert.Equal("Hàng 2nd · Như mới", item.VariantName);
        Assert.Equal("Sold", ctx.Set<ConsignmentItem>().Single().Status);
        Assert.Equal(10, ctx.Set<Product>().Single().StockQuantity);
    }

    [Fact]
    public async Task Order_UsedItem_QuantityMustBeOne_AndNotAlreadySold_AndBelongsToProduct()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var other = SeedProduct(ctx);
        var used = SeedUsed(ctx, p.Slug);
        var sold = SeedUsed(ctx, p.Slug, status: "Sold");
        var foreign = SeedUsed(ctx, other.Slug);
        var orders = OrderSvc(uow);

        await Assert.ThrowsAsync<BusinessException>(() => Place(orders, p.Id, 2, usedId: used.Id));
        await Assert.ThrowsAsync<BusinessException>(() => Place(orders, p.Id, 1, usedId: sold.Id));
        await Assert.ThrowsAsync<BusinessException>(() => Place(orders, p.Id, 1, usedId: foreign.Id));
    }

    [Fact]
    public async Task CancelOrder_UsedItemBackToSelling()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var used = SeedUsed(ctx, p.Slug);
        var orders = OrderSvc(uow);
        var order = await Place(orders, p.Id, 1, usedId: used.Id);

        await orders.UpdateStatusAsync(order.OrderCode, "Cancelled", null, "Admin");

        Assert.Equal("Selling", ctx.Set<ConsignmentItem>().Single().Status);
    }

    [Fact]
    public async Task ApproveConsignment_WithBaseProduct_LinksOnlyExistingProduct()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var item = SeedUsed(ctx, slug: null!, status: "PendingPricing");
        var svc = new ConsignmentService(uow);

        await Assert.ThrowsAsync<BusinessException>(() => svc.ApproveAsync(item.Id, 100_000m, "khong-ton-tai"));
        var ok = await svc.ApproveAsync(item.Id, 100_000m, p.Slug);

        Assert.Equal(p.Slug, ok!.BaseProductSlug);
        Assert.Equal("Selling", ok.Status);
    }

    [Fact]
    public void VariantPricing_Label_SkipsEmptyParts() =>
        Assert.Equal("Đỏ", VariantPricing.Label("  ", "Đỏ"));
}
