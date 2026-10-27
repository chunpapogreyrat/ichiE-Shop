using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Contracts.Ordering;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>
/// Hủy đơn. Từ microservice G3 tồn kho do Inventory service giữ: Core KHÔNG cộng/trừ tồn mà phát OrderPlaced khi đặt,
/// OrderCancelled khi hủy (đúng một lần) — Inventory trả hàng. Core vẫn tự hoàn lượt bán, lượt dùng coupon.
/// </summary>
public class OrderCancelTests
{
    private static CatalogProduct SeedProduct(TestDbContext ctx, int stock = 10, int sold = 0)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(),
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = 100_000m, StockQuantity = stock, SoldCount = sold,
            RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static Coupon SeedCoupon(TestDbContext ctx, string code = "OFF10")
    {
        var c = new Coupon
        {
            Code = code, DiscountType = "Amount", DiscountValue = 10_000m, Status = "Active",
            CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Set<Coupon>().Add(c);
        ctx.SaveChanges();
        return c;
    }

    private static (OrderService Svc, RecordingEvents Events) Svc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow)
    {
        var events = new RecordingEvents();
        return (new OrderService(uow, new CouponService(uow), events), events);
    }

    private static async Task<OrderDto> PlaceAsync(OrderService svc, CatalogProduct p, int qty, string? userId, string? coupon = null)
        => await svc.CreateAsync(new CreateOrderDto
        {
            UserId = userId,
            RecipientName = "Test",
            RecipientPhone = "0900000000",
            ShippingAddress = "Addr",
            CouponCode = coupon,
            Items = new List<CreateOrderItemDto> { new() { ProductId = p.Id, Quantity = qty } }
        });

    [Fact]
    public async Task Place_PublishesOrderPlaced_DoesNotTouchStockReplica()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, stock: 10, sold: 5);
        var (svc, events) = Svc(uow);

        var order = await PlaceAsync(svc, product, 3, "u1");

        var placed = Assert.Single(events.Of<OrderPlaced>());
        Assert.Equal((order.Id, order.OrderCode), (placed.OrderId, placed.OrderCode));
        Assert.Equal((product.Id, 3), (placed.Lines.Single().ProductId, placed.Lines.Single().Quantity));
        var p = ctx.Set<CatalogProduct>().Single();
        Assert.Equal((10, 8), (p.StockQuantity, p.SoldCount));
    }

    [Fact]
    public async Task Customer_CancelsOwnPending_PublishesOrderCancelled_RestoresSoldCountAndCoupon_AndWritesHistory()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, stock: 10, sold: 5);
        SeedCoupon(ctx);
        var (svc, events) = Svc(uow);
        var order = await PlaceAsync(svc, product, 3, "u1", "OFF10");
        Assert.Equal(1, ctx.Set<Coupon>().Single().UsedCount);

        var result = await svc.CancelByCustomerAsync(order.OrderCode, "u1", "Đặt nhầm");

        Assert.Equal("Cancelled", result!.OrderStatus);
        var p = ctx.Set<CatalogProduct>().Single();
        Assert.Equal((10, 5), (p.StockQuantity, p.SoldCount));
        Assert.Equal(0, ctx.Set<Coupon>().Single().UsedCount);
        Assert.Contains(result.Histories, h => h.Note!.Contains("Đặt nhầm"));
        Assert.Equal(order.Id, Assert.Single(events.Of<OrderCancelled>()).OrderId);
    }

    [Fact]
    public async Task Customer_CannotCancelSomeoneElsesOrder_ReturnsNull_AndChangesNothing()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, events) = Svc(uow);
        var order = await PlaceAsync(svc, product, 2, "owner");

        Assert.Null(await svc.CancelByCustomerAsync(order.OrderCode, "intruder", null));
        Assert.Null(await svc.CancelByCustomerAsync("NOPE", "owner", null));
        Assert.Equal("Pending", ctx.Set<Order>().Single().OrderStatus);
        Assert.Empty(events.Of<OrderCancelled>());
    }

    [Theory]
    [InlineData("Confirmed")]
    [InlineData("Delivering")]
    [InlineData("Completed")]
    public async Task Customer_CannotCancel_WhenNotPending(string status)
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, events) = Svc(uow);
        var order = await PlaceAsync(svc, product, 1, "u1");
        await svc.UpdateStatusAsync(order.OrderCode, status, null);

        await Assert.ThrowsAsync<BusinessException>(() => svc.CancelByCustomerAsync(order.OrderCode, "u1", null));
        Assert.Empty(events.Of<OrderCancelled>());
    }

    [Fact]
    public async Task Customer_CancelTwice_SecondThrows_OrderCancelledPublishedOnce()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, stock: 10);
        var (svc, events) = Svc(uow);
        var order = await PlaceAsync(svc, product, 4, "u1");

        await svc.CancelByCustomerAsync(order.OrderCode, "u1", null);
        await Assert.ThrowsAsync<BusinessException>(() => svc.CancelByCustomerAsync(order.OrderCode, "u1", null));

        Assert.Single(events.Of<OrderCancelled>());
    }

    [Fact]
    public async Task Admin_Cancel_PublishesOnce_AndCancelledOrderCannotBeReopened()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, stock: 10);
        var (svc, events) = Svc(uow);
        var order = await PlaceAsync(svc, product, 2, null);

        var cancelled = await svc.UpdateStatusAsync(order.OrderCode, "cancelled", "Hết hàng");   // khác hoa/thường vẫn chuẩn hóa
        Assert.Equal("Cancelled", cancelled!.OrderStatus);

        await Assert.ThrowsAsync<BusinessException>(() => svc.UpdateStatusAsync(order.OrderCode, "Pending", null));
        // Hủy lại lần nữa không báo Inventory trả hàng lần 2.
        await svc.UpdateStatusAsync(order.OrderCode, "Cancelled", null);
        Assert.Single(events.Of<OrderCancelled>());
    }

    [Fact]
    public async Task StockReservationFailed_CancelsPendingOrder_WithoutOrderCancelled_AndIgnoresDuplicates()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, stock: 10, sold: 2);
        SeedCoupon(ctx);
        var (svc, events) = Svc(uow);
        var order = await PlaceAsync(svc, product, 1, "u1", "OFF10");

        await svc.OnStockReservationFailedAsync(order.Id, "'X' không đủ tồn kho (còn 0).");
        await svc.OnStockReservationFailedAsync(order.Id, "lặp");

        var saved = ctx.Set<Order>().Single();
        Assert.Equal("Cancelled", saved.OrderStatus);
        Assert.Single(ctx.Set<OrderStatusHistory>(), h => h.Note!.StartsWith("Hết hàng — đơn tự hủy"));
        Assert.Equal((2, 0), (ctx.Set<CatalogProduct>().Single().SoldCount, ctx.Set<Coupon>().Single().UsedCount));
        Assert.Empty(events.Of<OrderCancelled>());
    }

    [Fact]
    public async Task StockReserved_AfterCustomerCancelled_IsIgnored()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, _) = Svc(uow);
        var order = await PlaceAsync(svc, product, 1, "u1");
        await svc.CancelByCustomerAsync(order.OrderCode, "u1", null);

        await svc.OnStockReservedAsync(order.Id);

        Assert.DoesNotContain(ctx.Set<OrderStatusHistory>(), h => h.Status == OrderService.StockReservedLabel);
    }
}
