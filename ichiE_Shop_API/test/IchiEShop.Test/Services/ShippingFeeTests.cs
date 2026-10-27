using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>Phí vận chuyển tính theo phương thức đã chọn (Sprint B3, vá R5 — trước đây server luôn tính như
/// giao hàng tiêu chuẩn dù khách chọn hỏa tốc).</summary>
public class ShippingFeeTests
{
    // ───────────────────────── ShippingMethods.CalculateFee (hàm thuần, không cần DB) ─────────────────────────

    [Theory]
    [InlineData(0, 30_000)]
    [InlineData(499_999, 30_000)]
    [InlineData(500_000, 0)]        // đúng ngưỡng miễn ship
    [InlineData(2_000_000, 0)]
    public void CalculateFee_Standard_IsFreeAtOrAboveThreshold(decimal subtotal, decimal expectedFee)
    {
        Assert.Equal(expectedFee, ShippingMethods.CalculateFee(ShippingMethods.Standard, subtotal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(499_999)]
    [InlineData(500_000)]
    [InlineData(5_000_000)]
    public void CalculateFee_Express_NeverFree(decimal subtotal)
    {
        Assert.Equal(55_000m, ShippingMethods.CalculateFee(ShippingMethods.Express, subtotal));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Phương thức lạ chưa từng thấy")]
    public void CalculateFee_UnknownOrMissingMethod_FallsBackToStandard(string? method)
    {
        Assert.Equal(30_000m, ShippingMethods.CalculateFee(method, 0));
        Assert.Equal(0m, ShippingMethods.CalculateFee(method, 500_000m));   // vẫn được miễn ship như tiêu chuẩn
    }

    [Fact]
    public void CalculateFee_IsCaseInsensitive()
    {
        Assert.Equal(55_000m, ShippingMethods.CalculateFee("giao hàng hỏa tốc", 0));
        Assert.Equal(55_000m, ShippingMethods.CalculateFee("GIAO HÀNG HỎA TỐC", 1_000_000m));
    }

    // ───────────────────────── OrderService.CreateAsync — đặt hàng thật ─────────────────────────

    private static CatalogProduct SeedProduct(TestDbContext ctx, decimal price)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(),
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = price, StockQuantity = 10, RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static OrderService Svc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow)
        => new(uow, new CouponService(uow), new RecordingEvents());

    private static CreateOrderDto Order(CatalogProduct p, string? shippingMethod) => new()
    {
        RecipientName = "Test", RecipientPhone = "0900000000", ShippingAddress = "Addr",
        ShippingMethod = shippingMethod,
        Items = new List<CreateOrderItemDto> { new() { ProductId = p.Id, Quantity = 1 } }
    };

    [Fact]
    public async Task CreateAsync_ExpressOnSmallOrder_ChargesExpressFee_NotStandardFee()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, 100_000m);
        var svc = Svc(uow);

        var order = await svc.CreateAsync(Order(product, ShippingMethods.Express));

        Assert.Equal(55_000m, order.ShippingFee);
        Assert.Equal(155_000m, order.GrandTotal);   // 100k hàng + 55k ship hỏa tốc
    }

    [Fact]
    public async Task CreateAsync_ExpressOnLargeOrder_StillCharged_NotFree()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, 1_000_000m);   // vượt ngưỡng miễn ship
        var svc = Svc(uow);

        var order = await svc.CreateAsync(Order(product, ShippingMethods.Express));

        Assert.Equal(55_000m, order.ShippingFee);     // hỏa tốc không bao giờ miễn phí dù đơn lớn
        Assert.Equal(1_055_000m, order.GrandTotal);
    }

    [Fact]
    public async Task CreateAsync_StandardOnLargeOrder_IsFree()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, 1_000_000m);
        var svc = Svc(uow);

        var order = await svc.CreateAsync(Order(product, ShippingMethods.Standard));

        Assert.Equal(0m, order.ShippingFee);
        Assert.Equal(1_000_000m, order.GrandTotal);
    }

    [Fact]
    public async Task CreateAsync_MissingShippingMethod_DefaultsToStandardFee_NotUncharged()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx, 100_000m);
        var svc = Svc(uow);

        var order = await svc.CreateAsync(Order(product, null));

        Assert.Equal(30_000m, order.ShippingFee);
        Assert.Equal(130_000m, order.GrandTotal);
    }
}
