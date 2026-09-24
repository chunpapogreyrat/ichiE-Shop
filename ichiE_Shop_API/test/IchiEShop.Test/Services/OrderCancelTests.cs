using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class OrderCancelTests
{
    private static Product SeedProduct(TestDbContext ctx, int stock = 10, int sold = 0)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new Product
        {
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = 100_000m, StockQuantity = stock, SoldCount = sold,
            CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Set<Product>().Add(p);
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

    private static OrderService Svc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow)
        => new(uow, new CouponService(uow));

    private static async Task<OrderDto> PlaceAsync(OrderService svc, Product p, int qty, string? userId, string? coupon = null)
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
    public async Task Customer_CancelsOwnPending_RestoresStockSoldCountAndCoupon_AndWritesHistory()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, stock: 10, sold: 5);
        var coupon = SeedCoupon(ctx);
        var svc = Svc(uow);
        var order = await PlaceAsync(svc, product, 3, "u1", "OFF10");
        Assert.Equal(7, ctx.Set<Product>().Single().StockQuantity);
        Assert.Equal(1, ctx.Set<Coupon>().Single().UsedCount);

        var result = await svc.CancelByCustomerAsync(order.OrderCode, "u1", "Đặt nhầm");

        Assert.Equal("Cancelled", result!.OrderStatus);
        var p = ctx.Set<Product>().Single();
        Assert.Equal(10, p.StockQuantity);
        Assert.Equal(5, p.SoldCount);
        Assert.Equal(0, ctx.Set<Coupon>().Single().UsedCount);
        Assert.Contains(result.Histories, h => h.Note!.Contains("Đặt nhầm"));
    }

    [Fact]
    public async Task Customer_CannotCancelSomeoneElsesOrder_ReturnsNull_AndChangesNothing()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var svc = Svc(uow);
        var order = await PlaceAsync(svc, product, 2, "owner");

        Assert.Null(await svc.CancelByCustomerAsync(order.OrderCode, "intruder", null));
        Assert.Null(await svc.CancelByCustomerAsync("NOPE", "owner", null));
        Assert.Equal("Pending", ctx.Set<Order>().Single().OrderStatus);
        Assert.Equal(8, ctx.Set<Product>().Single().StockQuantity);
    }

    [Theory]
    [InlineData("Confirmed")]
    [InlineData("Delivering")]
    [InlineData("Completed")]
    public async Task Customer_CannotCancel_WhenNotPending(string status)
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var svc = Svc(uow);
        var order = await PlaceAsync(svc, product, 1, "u1");
        await svc.UpdateStatusAsync(order.OrderCode, status, null);

        await Assert.ThrowsAsync<BusinessException>(() => svc.CancelByCustomerAsync(order.OrderCode, "u1", null));
        Assert.Equal(9, ctx.Set<Product>().Single().StockQuantity);
    }

    [Fact]
    public async Task Customer_CancelTwice_SecondThrows_StockRestoredOnlyOnce()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, stock: 10);
        var svc = Svc(uow);
        var order = await PlaceAsync(svc, product, 4, "u1");

        await svc.CancelByCustomerAsync(order.OrderCode, "u1", null);
        await Assert.ThrowsAsync<BusinessException>(() => svc.CancelByCustomerAsync(order.OrderCode, "u1", null));

        Assert.Equal(10, ctx.Set<Product>().Single().StockQuantity);
    }

    [Fact]
    public async Task Admin_CancelRestoresStock_AndCancelledOrderCannotBeReopened()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, stock: 10);
        var svc = Svc(uow);
        var order = await PlaceAsync(svc, product, 2, null);

        var cancelled = await svc.UpdateStatusAsync(order.OrderCode, "cancelled", "Hết hàng");   // khác hoa/thường vẫn chuẩn hóa
        Assert.Equal("Cancelled", cancelled!.OrderStatus);
        Assert.Equal(10, ctx.Set<Product>().Single().StockQuantity);

        await Assert.ThrowsAsync<BusinessException>(() => svc.UpdateStatusAsync(order.OrderCode, "Pending", null));
        // Hủy lại lần nữa không hoàn kho lần 2.
        await svc.UpdateStatusAsync(order.OrderCode, "Cancelled", null);
        Assert.Equal(10, ctx.Set<Product>().Single().StockQuantity);
    }
}
