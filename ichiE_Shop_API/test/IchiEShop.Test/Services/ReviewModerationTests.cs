using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>Sprint C2 (CNPM FR-08/FR-12): kiểm duyệt đánh giá + điểm sản phẩm theo đánh giá đang hiện.</summary>
public class ReviewModerationTests
{
    private static CatalogProduct SeedProduct(TestDbContext ctx, decimal rating = 0m, int count = 0)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(),
            Name = "Gundam " + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1, Price = 1m,
            Rating = rating, ReviewCount = count, RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static Review SeedReview(TestDbContext ctx, int productId, int rating, string status = "Approved", string content = "Rất đẹp")
    {
        var r = new Review { ProductId = productId, AuthorName = "Khách", Rating = rating, Content = content, Status = status, CreatedAt = DateTime.UtcNow };
        ctx.Set<Review>().Add(r);
        ctx.SaveChanges();
        return r;
    }

    [Fact]
    public async Task Hide_RemovesFromProductAverage_Show_AddsBack()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, rating: 4m, count: 2);   // 2 đánh giá mẫu, trung bình 4
        var r = SeedReview(ctx, p.Id, 1);
        // đồng bộ điểm như khi đánh giá được tạo qua CreateAsync: (4*2+1)/3 = 3
        p.Rating = 3m; p.ReviewCount = 3; ctx.SaveChanges();
        var svc = new ReviewService(uow, new RecordingEvents());

        var hidden = await svc.SetStatusAsync(r.Id, "Hidden");
        Assert.Equal("Hidden", hidden!.Status);
        Assert.Equal(2, ctx.Set<CatalogProduct>().Single().ReviewCount);
        Assert.Equal(4m, ctx.Set<CatalogProduct>().Single().Rating);

        await svc.SetStatusAsync(r.Id, "Approved");
        Assert.Equal(3, ctx.Set<CatalogProduct>().Single().ReviewCount);
        Assert.Equal(3m, ctx.Set<CatalogProduct>().Single().Rating);
    }

    [Fact]
    public async Task SetStatus_SameStatus_NoDoubleCounting()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, rating: 5m, count: 1);
        var r = SeedReview(ctx, p.Id, 5);
        var svc = new ReviewService(uow, new RecordingEvents());

        await svc.SetStatusAsync(r.Id, "Approved");
        Assert.Equal(1, ctx.Set<CatalogProduct>().Single().ReviewCount);
    }

    [Fact]
    public async Task HidingLastReview_ResetsToZero()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, rating: 5m, count: 1);
        var r = SeedReview(ctx, p.Id, 5);

        await new ReviewService(uow, new RecordingEvents()).SetStatusAsync(r.Id, "Hidden");

        Assert.Equal(0, ctx.Set<CatalogProduct>().Single().ReviewCount);
        Assert.Equal(0m, ctx.Set<CatalogProduct>().Single().Rating);
    }

    [Fact]
    public async Task SetStatus_InvalidOrUnknown()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var r = SeedReview(ctx, SeedProduct(ctx).Id, 3);
        var svc = new ReviewService(uow, new RecordingEvents());

        await Assert.ThrowsAsync<BusinessException>(() => svc.SetStatusAsync(r.Id, "Deleted"));
        Assert.Null(await svc.SetStatusAsync(9999, "Hidden"));
    }

    [Fact]
    public async Task PublicList_ExcludesHidden()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        SeedReview(ctx, p.Id, 5);
        SeedReview(ctx, p.Id, 1, status: "Hidden");

        var list = await new ReviewService(uow, new RecordingEvents()).GetByProductAsync(p.Id);
        Assert.Single(list);
    }

    [Fact]
    public async Task AdminList_FiltersByStatusRatingAndSearch()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        SeedReview(ctx, p.Id, 5, content: "Tuyệt vời");
        SeedReview(ctx, p.Id, 1, status: "Hidden", content: "Spam link");
        SeedReview(ctx, p.Id, 4, content: "Ổn");
        var svc = new ReviewService(uow, new RecordingEvents());

        Assert.Equal(3, (await svc.GetPagedAdminAsync(new ReviewQueryParams())).TotalItems);
        Assert.Single((await svc.GetPagedAdminAsync(new ReviewQueryParams { Status = "Hidden" })).Items);
        Assert.Single((await svc.GetPagedAdminAsync(new ReviewQueryParams { Rating = 4 })).Items);
        Assert.Single((await svc.GetPagedAdminAsync(new ReviewQueryParams { Search = "Spam" })).Items);
        Assert.Equal(3, (await svc.GetPagedAdminAsync(new ReviewQueryParams { Search = "Gundam" })).TotalItems);   // tìm theo tên sản phẩm
    }
}
