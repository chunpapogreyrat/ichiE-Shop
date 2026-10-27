using IchiEShop.Application.Common;
using IchiEShop.Caching;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using Microsoft.Extensions.Caching.Memory;

namespace IchiEShop.Test.Services;

/// <summary>Quản lý ảnh sản phẩm — tải lên/xóa/đặt ảnh chính (Sprint B4, ĐATN FR-07: trước đây form admin chỉ
/// hiện ảnh seed, không sửa được).</summary>
public class ProductImageTests
{
    private static (ProductService Svc, FakeFileStorage Storage) Svc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow)
    {
        var storage = new FakeFileStorage();
        return (new ProductService(uow, new DataCached(new MemoryCache(new MemoryCacheOptions())), storage, new RecordingEvents()), storage);
    }

    private static Product SeedProduct(TestDbContext ctx)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new Product
        {
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = 100_000m, StockQuantity = 10, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Set<Product>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static Stream Bytes(string contentType = "image/jpeg") => TestImage.Stream(contentType);

    // ───────────────────────── AddImageAsync ─────────────────────────

    [Fact]
    public async Task AddImageAsync_FirstImage_BecomesPrimaryAtPositionZero()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, storage) = Svc(uow);

        var image = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);

        Assert.True(image.IsPrimary);
        Assert.Equal(0, image.Position);
        Assert.Single(storage.Saved);
        Assert.Equal(image.ImageUrl, storage.Saved[0].Url);
        Assert.Equal("products", storage.Saved[0].Folder);
        Assert.Equal(product.Id, storage.Saved[0].OwnerId);
    }

    [Fact]
    public async Task AddImageAsync_SecondImage_NotPrimary_PositionIncrements()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, _) = Svc(uow);
        await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);

        var second = await svc.AddImageAsync(product.Id, Bytes("image/png"), "image/png", 100);

        Assert.False(second.IsPrimary);
        Assert.Equal(1, second.Position);
    }

    [Fact]
    public async Task AddImageAsync_ProductNotFound_ThrowsBusinessException()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var (svc, storage) = Svc(uow);

        await Assert.ThrowsAsync<BusinessException>(() => svc.AddImageAsync(9999, Bytes(), "image/jpeg", 100));

        Assert.Empty(storage.Saved);   // không lưu file lên đĩa nếu sản phẩm không tồn tại
    }

    [Theory]
    [InlineData("application/pdf")]
    [InlineData("text/plain")]
    [InlineData(null)]
    public async Task AddImageAsync_DisallowedContentType_ThrowsBusinessException_DoesNotSaveFile(string? contentType)
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, storage) = Svc(uow);

        await Assert.ThrowsAsync<BusinessException>(() => svc.AddImageAsync(product.Id, Bytes(), contentType!, 100));

        Assert.Empty(storage.Saved);
    }

    [Fact]
    public async Task AddImageAsync_TooLarge_ThrowsBusinessException_DoesNotSaveFile()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, storage) = Svc(uow);

        await Assert.ThrowsAsync<BusinessException>(() =>
            svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", ImageUploadPolicy.MaxSizeBytes + 1));

        Assert.Empty(storage.Saved);
    }

    // ───────────────────────── DeleteImageAsync ─────────────────────────

    [Fact]
    public async Task DeleteImageAsync_NonPrimary_RemovesIt_PrimaryUnchanged()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, storage) = Svc(uow);
        var first = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);
        var second = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);

        await svc.DeleteImageAsync(product.Id, second.Id);

        var remaining = await svc.GetImagesAsync(product.Id);
        Assert.Single(remaining);
        Assert.Equal(first.Id, remaining[0].Id);
        Assert.True(remaining[0].IsPrimary);
        Assert.Contains(second.ImageUrl, storage.Deleted);
    }

    [Fact]
    public async Task DeleteImageAsync_Primary_PromotesNextByPosition()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, _) = Svc(uow);
        var first = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);    // primary, position 0
        var second = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);   // position 1

        await svc.DeleteImageAsync(product.Id, first.Id);

        var remaining = await svc.GetImagesAsync(product.Id);
        Assert.Single(remaining);
        Assert.Equal(second.Id, remaining[0].Id);
        Assert.True(remaining[0].IsPrimary);   // được đôn lên làm ảnh chính
    }

    [Fact]
    public async Task DeleteImageAsync_LastRemainingImage_LeavesEmptyGallery()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, _) = Svc(uow);
        var only = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);

        await svc.DeleteImageAsync(product.Id, only.Id);

        Assert.Empty(await svc.GetImagesAsync(product.Id));
    }

    [Fact]
    public async Task DeleteImageAsync_NotFound_ThrowsBusinessException()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, storage) = Svc(uow);

        await Assert.ThrowsAsync<BusinessException>(() => svc.DeleteImageAsync(product.Id, 999));

        Assert.Empty(storage.Deleted);
    }

    [Fact]
    public async Task DeleteImageAsync_ImageBelongsToAnotherProduct_ThrowsBusinessException()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var productA = SeedProduct(ctx);
        var productB = SeedProduct(ctx);
        var (svc, _) = Svc(uow);
        var image = await svc.AddImageAsync(productA.Id, Bytes(), "image/jpeg", 100);

        await Assert.ThrowsAsync<BusinessException>(() => svc.DeleteImageAsync(productB.Id, image.Id));
        Assert.Single(await svc.GetImagesAsync(productA.Id));   // ảnh của sản phẩm A không bị đụng tới
    }

    // ───────────────────────── SetPrimaryImageAsync ─────────────────────────

    [Fact]
    public async Task SetPrimaryImageAsync_SwitchesFlag_ExactlyOnePrimary()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, _) = Svc(uow);
        var first = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);
        var second = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);

        await svc.SetPrimaryImageAsync(product.Id, second.Id);

        var images = await svc.GetImagesAsync(product.Id);
        Assert.Single(images, i => i.IsPrimary);
        Assert.True(images.First(i => i.Id == second.Id).IsPrimary);
        Assert.False(images.First(i => i.Id == first.Id).IsPrimary);
    }

    [Fact]
    public async Task SetPrimaryImageAsync_NotFound_ThrowsBusinessException()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, _) = Svc(uow);
        await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);

        await Assert.ThrowsAsync<BusinessException>(() => svc.SetPrimaryImageAsync(product.Id, 999));
    }

    // ───────────────────────── GetImagesAsync ─────────────────────────

    [Fact]
    public async Task GetImagesAsync_OrdersPrimaryFirst_ThenByPosition()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var product = SeedProduct(ctx);
        var (svc, _) = Svc(uow);
        var first = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);
        var second = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);
        var third = await svc.AddImageAsync(product.Id, Bytes(), "image/jpeg", 100);
        await svc.SetPrimaryImageAsync(product.Id, third.Id);   // ảnh chính giờ không còn ở vị trí 0

        var images = await svc.GetImagesAsync(product.Id);

        Assert.Equal(new[] { third.Id, first.Id, second.Id }, images.Select(i => i.Id));
    }
}
