using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>Sprint B6: xác nhận thanh toán (R8) + người thao tác trong lịch sử đơn (R7).</summary>
public class OrderPaymentTests
{
    private static CatalogProduct SeedProduct(TestDbContext ctx)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(),
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = 100_000m, StockQuantity = 10, RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static (OrderService Svc, TestDbContext Ctx) Create()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        return (new OrderService(uow, new CouponService(uow), new RecordingEvents()), ctx);
    }

    private static Task<OrderDto> PlaceAsync(OrderService svc, CatalogProduct p, string? userId, string payment = "COD")
        => svc.CreateAsync(new CreateOrderDto
        {
            UserId = userId, RecipientName = "Test", RecipientPhone = "0900000000", ShippingAddress = "Addr",
            PaymentMethod = payment,
            Items = new List<CreateOrderItemDto> { new() { ProductId = p.Id, Quantity = 1 } }
        });

    [Theory]
    [InlineData("u1", "Khách hàng")]
    [InlineData(null, "Khách vãng lai")]
    public async Task Create_RecordsWhoPlacedTheOrder(string? userId, string expected)
    {
        var (svc, ctx) = Create();
        var order = await PlaceAsync(svc, SeedProduct(ctx), userId);

        Assert.Equal(expected, order.Histories.Single().ChangedBy);
    }

    [Fact]
    public async Task UpdateStatus_RecordsActor_DefaultsToSystem()
    {
        var (svc, ctx) = Create();
        var order = await PlaceAsync(svc, SeedProduct(ctx), "u1");

        var a = await svc.UpdateStatusAsync(order.OrderCode, "Confirmed", null, "Admin ichiE (Admin)");
        var b = await svc.UpdateStatusAsync(order.OrderCode, "Delivering", null);

        Assert.Equal("Admin ichiE (Admin)", a!.Histories.Last().ChangedBy);
        Assert.Equal("Hệ thống", b!.Histories.Last().ChangedBy);
    }

    [Fact]
    public async Task ConfirmPayment_MarksPaid_AndWritesHistoryWithActor()
    {
        var (svc, ctx) = Create();
        var order = await PlaceAsync(svc, SeedProduct(ctx), "u1", "BANK");

        var paid = await svc.ConfirmPaymentAsync(order.OrderCode, "  GD 123456 ", "Nhân viên A (Staff)");

        Assert.Equal("Paid", paid!.PaymentStatus);
        var h = paid.Histories.Last();
        Assert.Equal("Đã xác nhận thanh toán", h.Status);
        Assert.Equal("GD 123456", h.Note);
        Assert.Equal("Nhân viên A (Staff)", h.ChangedBy);
        Assert.Equal("Pending", paid.OrderStatus);   // xác nhận tiền không tự đổi trạng thái giao hàng
    }

    [Fact]
    public async Task ConfirmPayment_Twice_Throws()
    {
        var (svc, ctx) = Create();
        var order = await PlaceAsync(svc, SeedProduct(ctx), "u1", "BANK");
        await svc.ConfirmPaymentAsync(order.OrderCode, null, "A");

        await Assert.ThrowsAsync<BusinessException>(() => svc.ConfirmPaymentAsync(order.OrderCode, null, "A"));
    }

    [Fact]
    public async Task ConfirmPayment_CancelledOrder_Throws()
    {
        var (svc, ctx) = Create();
        var order = await PlaceAsync(svc, SeedProduct(ctx), "u1", "BANK");
        await svc.UpdateStatusAsync(order.OrderCode, "Cancelled", null, "A");

        await Assert.ThrowsAsync<BusinessException>(() => svc.ConfirmPaymentAsync(order.OrderCode, null, "A"));
    }

    [Fact]
    public async Task ConfirmPayment_UnknownOrder_ReturnsNull()
    {
        var (svc, _) = Create();
        Assert.Null(await svc.ConfirmPaymentAsync("ICHIE-000000", null, "A"));
    }

    [Fact]
    public async Task CompletingCodOrder_AutoMarksPaid()
    {
        var (svc, ctx) = Create();
        var order = await PlaceAsync(svc, SeedProduct(ctx), "u1", "COD");

        var done = await svc.UpdateStatusAsync(order.OrderCode, "Completed", null, "Admin (Admin)");

        Assert.Equal("Paid", done!.PaymentStatus);
        Assert.Contains(done.Histories, x => x.Status == "Đã xác nhận thanh toán" && x.Note == "Đã thu tiền COD khi giao hàng");
    }

    [Fact]
    public async Task CompletingBankOrder_DoesNotAutoMarkPaid()
    {
        var (svc, ctx) = Create();
        var order = await PlaceAsync(svc, SeedProduct(ctx), "u1", "BANK");

        var done = await svc.UpdateStatusAsync(order.OrderCode, "Completed", null, "Admin (Admin)");

        Assert.Equal("Unpaid", done!.PaymentStatus);   // chuyển khoản phải được xác nhận tay
    }

    [Fact]
    public async Task CustomerCancel_RecordsCustomerAsActor()
    {
        var (svc, ctx) = Create();
        var order = await PlaceAsync(svc, SeedProduct(ctx), "u1");

        var c = await svc.CancelByCustomerAsync(order.OrderCode, "u1", null);

        Assert.Equal("Khách hàng", c!.Histories.Last().ChangedBy);
    }
}
