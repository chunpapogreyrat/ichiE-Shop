using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>R15: ảnh khách gửi kèm form Gửi bài viết / Ký gửi đồ cũ được lưu thật, kiểm hết trước khi lưu.</summary>
public class SubmissionImageTests
{
    private static UploadedImage Img(string type = "image/jpeg", int bytes = 100) => new(new MemoryStream(new byte[bytes]), type, bytes);

    private static int SeedCategory(TestDbContext ctx)
    {
        var c = new BlogCategory { Title = "Review", Slug = "review-" + Guid.NewGuid().ToString("N")[..6] };
        ctx.Set<BlogCategory>().Add(c);
        ctx.SaveChanges();
        return c.Id;
    }

    private static SubmitConsignmentDto Item() => new() { Name = "RG Zaku cũ", Condition = "good", SellerName = "An", SellerContact = "0900000000" };

    [Fact]
    public async Task Blog_SavesImagesInOrder_FirstBecomesThumbnail()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var storage = new FakeFileStorage();
        var dto = new SubmitBlogPostDto { BlogCategoryId = SeedCategory(ctx), Title = "Build log", Content = "…", SubmitterName = "An" };

        await new BlogService(uow, storage).SubmitAsync(dto, new[] { Img(), Img("image/png") });

        var post = ctx.Set<BlogPost>().Single();
        var imgs = ctx.Set<BlogPostImage>().OrderBy(i => i.Position).ToList();
        Assert.Equal(2, imgs.Count);
        Assert.All(storage.Saved, f => Assert.Equal(("blog", post.Id), (f.Folder, f.OwnerId)));
        Assert.Equal(imgs[0].ImageUrl, post.Thumbnail);
        Assert.Equal("Pending", post.Status);
    }

    [Fact]
    public async Task Consignment_SavesImages_AdminDetailListsThem()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var storage = new FakeFileStorage();
        var svc = new ConsignmentService(uow, storage);

        var created = await svc.SubmitAsync(Item(), new[] { Img(), Img("image/webp"), Img() });

        Assert.Equal(3, ctx.Set<ConsignmentImage>().Count());
        var admin = await svc.GetAdminByIdAsync(created.Id);
        Assert.Equal(storage.Saved.Select(f => f.Url), admin!.Images);
    }

    [Fact]
    public async Task InvalidImage_RejectedBeforeAnythingSaved()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var storage = new FakeFileStorage();

        await Assert.ThrowsAsync<BusinessException>(() => new ConsignmentService(uow, storage).SubmitAsync(Item(), new[] { Img(), Img("application/pdf") }));
        await Assert.ThrowsAsync<BusinessException>(() => new ConsignmentService(uow, storage).SubmitAsync(Item(), new[] { Img(), Img(bytes: (int)ImageUploadPolicy.MaxSizeBytes + 1) }));
        await Assert.ThrowsAsync<BusinessException>(() => new ConsignmentService(uow, storage).SubmitAsync(Item(), Enumerable.Range(0, SubmissionImages.MaxCount + 1).Select(_ => Img()).ToArray()));

        Assert.Empty(ctx.Set<ConsignmentItem>());
        Assert.Empty(storage.Saved);
    }

    [Fact]
    public async Task StorageFailsMidway_CleansUpFilesAndItem()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var storage = new FakeFileStorage();
        // ảnh 1 lưu được, ảnh 2 lỗi ghi file
        var images = new[] { Img(), Img() };
        var first = true;
        var failing = new CallbackStorage(storage, () => { if (!first) storage.FailNextSave = true; first = false; });

        await Assert.ThrowsAsync<IOException>(() => new ConsignmentService(uow, failing).SubmitAsync(Item(), images));

        Assert.Empty(ctx.Set<ConsignmentItem>());
        Assert.Empty(ctx.Set<ConsignmentImage>());
        Assert.Equal(storage.Saved.Select(f => f.Url), storage.Deleted);
    }

    [Fact]
    public async Task NoImages_StillWorks_WithoutStorage()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        await new ConsignmentService(uow).SubmitAsync(Item());
        Assert.Single(ctx.Set<ConsignmentItem>());
    }

    /// <summary>Gọi callback trước mỗi lần lưu rồi chuyển cho storage thật của test.</summary>
    private sealed class CallbackStorage(FakeFileStorage inner, Action beforeSave) : IchiEShop.Application.Interfaces.Services.IFileStorage
    {
        public Task<string> SaveImageAsync(Stream content, string contentType, string folder, int ownerId)
        {
            beforeSave();
            return inner.SaveImageAsync(content, contentType, folder, ownerId);
        }
        public void Delete(string? imageUrl) => inner.Delete(imageUrl);
    }
}
