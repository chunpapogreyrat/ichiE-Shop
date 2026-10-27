using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>Đặt hàng theo biến thể (CNPM FR-09) + hàng cũ = món Chợ 2nd gắn với sản phẩm. Sản phẩm / biến thể là BẢN SAO danh mục
/// (microservice G4) — quản lý biến thể nằm ở Catalog service (IchiEShop.Catalog.Test).</summary>
public class OrderVariantTests
{
    private static OrderService OrderSvc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow) => new(uow, new CouponService(uow), new RecordingEvents());

    private static int _nextId;

    private static CatalogProduct SeedProduct(TestDbContext ctx, decimal price = 100_000m, decimal? sale = null, int stock = 10)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = Interlocked.Increment(ref _nextId), Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = price, SalePrice = sale, StockQuantity = stock, RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    /// <summary>Biến thể trong bản sao (do Catalog phát sang); tồn sản phẩm = tổng biến thể đang bật, như Catalog / Inventory tính.</summary>
    private static CatalogVariant AddVariant(TestDbContext ctx, CatalogProduct p, string? edition, string? color = null, int stock = 5,
        decimal? price = null, bool active = true)
    {
        var v = new CatalogVariant
        {
            Id = Interlocked.Increment(ref _nextId), ProductId = p.Id, Edition = edition, Color = color, StockQuantity = stock,
            Price = price, IsActive = active
        };
        ctx.Set<CatalogVariant>().Add(v);
        ctx.SaveChanges();
        p.StockQuantity = ctx.Set<CatalogVariant>().Where(x => x.ProductId == p.Id && x.IsActive).Sum(x => x.StockQuantity);
        ctx.SaveChanges();
        return v;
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

    private static Task<OrderDto> Place(OrderService svc, int productId, int qty, int? variantId = null, int? usedId = null)
        => svc.CreateAsync(new CreateOrderDto
        {
            UserId = "u1", RecipientName = "T", RecipientPhone = "0900000000", ShippingAddress = "A",
            Items = new List<CreateOrderItemDto> { new() { ProductId = productId, Quantity = qty, VariantId = variantId, ConsignmentItemId = usedId } }
        });

    // ───────────── Đặt hàng theo biến thể ─────────────

    [Fact]
    public async Task Order_WithVariant_UsesVariantPrice_AsksInventoryForVariant_SnapshotsName()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var v = AddVariant(ctx, p, "Limited", "Clear", stock: 5, price: 150_000m);

        var events = new RecordingEvents();
        var order = await Place(new OrderService(uow, new CouponService(uow), events), p.Id, 2, v.Id);

        var item = order.Items.Single();
        Assert.Equal(150_000m, item.UnitPrice);
        Assert.Equal("Limited · Clear", item.VariantName);
        Assert.Equal(v.Id, item.VariantId);
        // Tồn do Inventory trừ (saga, microservice G3): Core chỉ yêu cầu giữ đúng biến thể.
        var line = events.Of<IchiEShop.Contracts.Ordering.OrderPlaced>().Single().Lines.Single();
        Assert.Equal((p.Id, (int?)v.Id, 2), (line.ProductId, line.VariantId, line.Quantity));
        Assert.Equal(5, ctx.Set<CatalogVariant>().Single().StockQuantity);
    }

    [Fact]
    public async Task Order_ProductHasVariants_ButNoneChosen_Rejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        AddVariant(ctx, p, "Standard");

        await Assert.ThrowsAsync<BusinessException>(() => Place(OrderSvc(uow), p.Id, 1));
    }

    [Fact]
    public async Task Order_VariantOutOfStock_Rejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var v = AddVariant(ctx, p, "Limited", stock: 1);

        await Assert.ThrowsAsync<BusinessException>(() => Place(OrderSvc(uow), p.Id, 2, v.Id));
    }

    [Fact]
    public async Task Order_InactiveOrForeignVariant_Rejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var q = SeedProduct(ctx);
        var off = AddVariant(ctx, p, "Off", active: false);
        AddVariant(ctx, p, "On");
        var foreign = AddVariant(ctx, q, "Q");

        await Assert.ThrowsAsync<BusinessException>(() => Place(OrderSvc(uow), p.Id, 1, off.Id));
        await Assert.ThrowsAsync<BusinessException>(() => Place(OrderSvc(uow), p.Id, 1, foreign.Id));
    }

    [Fact]
    public async Task CancelOrder_RestoresVariantStock()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var v = AddVariant(ctx, p, "Limited", stock: 5);
        var orders = OrderSvc(uow);
        var order = await Place(orders, p.Id, 2, v.Id);

        await orders.CancelByCustomerAsync(order.OrderCode, "u1", null);

        Assert.Equal(5, ctx.Set<CatalogVariant>().Single().StockQuantity);
        Assert.Equal(5, ctx.Set<CatalogProduct>().Single().StockQuantity);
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
        Assert.Equal(10, ctx.Set<CatalogProduct>().Single().StockQuantity);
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
    public async Task GetUsedOptions_OnlySellingItemsOfThisProduct_CheapestFirst()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var other = SeedProduct(ctx);
        SeedUsed(ctx, p.Slug, 70_000m);
        SeedUsed(ctx, p.Slug, 60_000m);
        SeedUsed(ctx, p.Slug, status: "Sold");
        SeedUsed(ctx, other.Slug);
        var svc = new ConsignmentService(uow);

        var used = await svc.GetUsedOptionsAsync(p.Slug);

        Assert.Equal(new[] { 60_000m, 70_000m }, used.Select(u => u.Price).ToArray());   // rẻ nhất lên đầu
        Assert.All(used, u => Assert.Equal("Như mới", u.ConditionLabel));
        Assert.Empty(await svc.GetUsedOptionsAsync(" "));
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
}
