using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>Quy tắc dữ liệu đầu vào bổ sung khi rà toàn dự án (audit 2026-10-16).</summary>
public class InputRulesTests
{
    [Theory]
    [InlineData("image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, true)]
    [InlineData("image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, true)]
    [InlineData("image/webp", new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50 }, true)]
    [InlineData("image/png", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, false)]                 // JPEG khai là PNG
    [InlineData("image/png", new byte[] { 0x3C, 0x68, 0x74, 0x6D, 0x6C, 0x3E, 0, 0 }, false)] // "<html>" đổi đuôi
    [InlineData("image/webp", new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x41, 0x56, 0x49, 0x20 }, false)] // RIFF nhưng là AVI
    [InlineData("image/jpeg", new byte[] { 0xFF, 0xD8 }, false)]                               // file cụt
    [InlineData("image/gif", new byte[] { 0x47, 0x49, 0x46, 0x38 }, false)]                    // loại không nhận
    public void ImageSignature(string contentType, byte[] header, bool expected)
        => Assert.Equal(expected, ImageUploadPolicy.HasValidSignature(header, contentType));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(3, 3)]
    [InlineData(500, InputRules.MaxQuantityPerLine)]
    [InlineData((long)int.MaxValue + 5, InputRules.MaxQuantityPerLine)]   // cộng dồn từng làm tràn int → số âm
    public void ClampQuantity(long input, int expected) => Assert.Equal(expected, InputRules.ClampQuantity(input));

    [Theory]
    [InlineData(null, "COD")]
    [InlineData("", "COD")]
    [InlineData("momo", "MOMO")]
    [InlineData(" Bank ", "BANK")]
    [InlineData("XYZ", null)]
    public void PaymentMethod_Normalize(string? input, string? expected) => Assert.Equal(expected, PaymentMethods.Normalize(input));

    [Fact]
    public async Task CreateOrder_UnknownPaymentMethod_Rejected_NothingSaved()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var uid = Guid.NewGuid().ToString("N")[..8];
        ctx.Set<CatalogProduct>().Add(new CatalogProduct
        {
            Id = TestIds.Next(),
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1, Price = 100_000m,
            StockQuantity = 5, RowVersion = new byte[8]
        });
        ctx.SaveChanges();
        var product = ctx.Set<CatalogProduct>().Single();
        var svc = new OrderService(uow, new CouponService(uow), new RecordingEvents());

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(new CreateOrderDto
        {
            RecipientName = "A", RecipientPhone = "0900000000", ShippingAddress = "x", PaymentMethod = "XYZ",
            Items = { new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 } }
        }));

        Assert.Empty(ctx.Set<Order>());
        Assert.Equal(5, ctx.Set<CatalogProduct>().Single().StockQuantity);
    }
}
