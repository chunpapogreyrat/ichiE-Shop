using IchiEShop.Application.Common;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>Banner trang chủ (Sprint B5, ĐATN FR-07 phần banner) — admin thêm/sửa/xóa/bật-tắt, slider đọc banner đang bật.</summary>
public class BannerServiceTests
{
    private static (BannerService Svc, FakeFileStorage Storage, TestDbContext Ctx) Create()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var storage = new FakeFileStorage();
        return (new BannerService(uow, storage), storage, ctx);
    }

    private static Stream Bytes(string contentType = "image/jpeg") => TestImage.Stream(contentType);

    private static Banner Seed(TestDbContext ctx, int position, bool active, string url = "assets/images/banners/seed.png")
    {
        var b = new Banner { ImageUrl = url, Position = position, IsActive = active };
        ctx.Set<Banner>().Add(b);
        ctx.SaveChanges();
        return b;
    }

    [Fact]
    public async Task GetActiveAsync_OnlyActive_OrderedByPosition()
    {
        var (svc, _, ctx) = Create();
        Seed(ctx, 3, true); Seed(ctx, 1, true); Seed(ctx, 2, false);

        var list = await svc.GetActiveAsync();

        Assert.Equal(new[] { 1, 3 }, list.Select(b => b.Position).ToArray());
    }

    [Fact]
    public async Task GetAllAsync_IncludesInactive()
    {
        var (svc, _, ctx) = Create();
        Seed(ctx, 1, true); Seed(ctx, 2, false);

        Assert.Equal(2, (await svc.GetAllAsync()).Count);
    }

    [Fact]
    public async Task CreateAsync_SavesImageUnderBannersFolder_AndKeepsInactiveFlag()
    {
        var (svc, storage, _) = Create();

        var b = await svc.CreateAsync(Bytes("image/png"), "image/png", "  Sale tháng 10 ", "/Products?status=Sale", 5, isActive: false);

        Assert.Single(storage.Saved);
        Assert.Equal("banners", storage.Saved[0].Folder);
        Assert.Equal(b.Id, storage.Saved[0].OwnerId);
        Assert.Equal(storage.Saved[0].Url, b.ImageUrl);
        Assert.Equal("Sale tháng 10", b.Alt);   // cắt khoảng trắng
        Assert.False(b.IsActive);               // banner tạo ở trạng thái tắt vẫn tắt
    }

    [Theory]
    [InlineData("application/pdf", 100)]
    [InlineData("image/png", ImageUploadPolicy.MaxSizeBytes + 1)]
    public async Task CreateAsync_RejectsInvalidImage(string contentType, long size)
    {
        var (svc, storage, ctx) = Create();

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(new SizedStream(size), contentType, null, null, 0, true));

        Assert.Empty(storage.Saved);
        Assert.Empty(ctx.Set<Banner>());
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("//evil.example.com")]
    [InlineData("data:text/html,hi")]
    public async Task CreateAsync_RejectsUnsafeLink(string link)
    {
        var (svc, storage, ctx) = Create();

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(Bytes("image/png"), "image/png", null, link, 0, true));

        Assert.Empty(storage.Saved);
        Assert.Empty(ctx.Set<Banner>());
    }

    [Fact]
    public async Task CreateAsync_StorageFails_DoesNotLeaveBannerWithoutImage()
    {
        var (svc, storage, ctx) = Create();
        storage.FailNextSave = true;

        await Assert.ThrowsAsync<IOException>(() => svc.CreateAsync(Bytes("image/png"), "image/png", null, null, 0, true));

        Assert.Empty(ctx.Set<Banner>());
    }

    [Fact]
    public async Task UpdateAsync_WithoutNewImage_KeepsOldImage()
    {
        var (svc, storage, ctx) = Create();
        var seed = Seed(ctx, 1, true);

        var b = await svc.UpdateAsync(seed.Id, "Mới", "/Community", 9, false, null, null);

        Assert.NotNull(b);
        Assert.Equal(seed.ImageUrl, b!.ImageUrl);
        Assert.Equal(9, b.Position);
        Assert.False(b.IsActive);
        Assert.Empty(storage.Saved);
        Assert.Empty(storage.Deleted);
    }

    [Fact]
    public async Task UpdateAsync_WithNewImage_ReplacesAndDeletesOldFile()
    {
        var (svc, storage, ctx) = Create();
        var seed = Seed(ctx, 1, true, "http://localhost:5100/uploads/banners/1/old.jpg");

        var b = await svc.UpdateAsync(seed.Id, null, null, 1, true, Bytes("image/webp"), "image/webp");

        Assert.Equal(storage.Saved.Single().Url, b!.ImageUrl);
        Assert.Contains("http://localhost:5100/uploads/banners/1/old.jpg", storage.Deleted);
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ReturnsNull()
    {
        var (svc, _, _) = Create();
        Assert.Null(await svc.UpdateAsync(999, null, null, 0, true, null, null));
    }

    [Fact]
    public async Task DeleteAsync_RemovesBannerAndAsksStorageToDeleteFile()
    {
        var (svc, storage, ctx) = Create();
        var seed = Seed(ctx, 1, true);

        Assert.True(await svc.DeleteAsync(seed.Id));
        Assert.Empty(ctx.Set<Banner>());
        Assert.Contains(seed.ImageUrl, storage.Deleted);   // LocalFileStorage tự bỏ qua ảnh seed không do nó quản lý
        Assert.False(await svc.DeleteAsync(seed.Id));
    }

    // ───────────────────────── BannerLinks ─────────────────────────

    [Theory]
    [InlineData("products.html", "/Products")]
    [InlineData("products.html?category=gundam", "/Products?category=gundam")]
    [InlineData("about.html", "/Home/About")]
    [InlineData("/Community", "/Community")]
    [InlineData("https://shopee.vn/ichie", "https://shopee.vn/ichie")]
    [InlineData("", null)]
    [InlineData("javascript:alert(1)", null)]
    public void BannerLinks_Normalize(string input, string? expected) =>
        Assert.Equal(expected, BannerLinks.Normalize(input));
}

/// <summary>Stream báo độ dài tùy ý (kiểm giới hạn 5MB mà không cấp phát 5MB thật).</summary>
internal sealed class SizedStream : MemoryStream
{
    private readonly long _length;
    public SizedStream(long length) : base(new byte[1]) => _length = length;
    public override long Length => _length;
}
