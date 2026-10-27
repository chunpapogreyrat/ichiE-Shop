using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Application.Services;
using IchiEShop.Catalog.Domain;
using IchiEShop.Catalog.Test.TestSupport;
using IchiEShop.Contracts.Catalog;

namespace IchiEShop.Catalog.Test.Services;

/// <summary>
/// Sự kiện của Catalog service (microservice G4): phát <c>ProductCatalogChanged</c> / <c>CategoryCatalogChanged</c> cho Core và
/// Inventory giữ bản sao; nhận lượt bán / điểm đánh giá do Core báo lại.
/// </summary>
public class CatalogEventsTests
{
    private static Product SeedProduct(CatalogTestDb ctx, int sold = 0, decimal rating = 0m, int reviews = 0)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new Product
        {
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1, Price = 100_000m, StockQuantity = 5,
            SoldCount = sold, Rating = rating, ReviewCount = reviews, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Products.Add(p);
        ctx.SaveChanges();
        return p;
    }

    [Fact]
    public async Task CreateProduct_PublishesFullCatalogEvent_ForCoreReplica()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var events = new RecordingEvents();
        var svc = new ProductService(uow, new FakeFileStorage(), events);

        var created = await svc.CreateAsync(new CreateProductDto
        {
            Name = "RG Nu", Slug = "rg-nu", SKU = "RG-NU", CategoryId = 3, BrandId = 2, Price = 900_000m, SalePrice = 850_000m,
            StockQuantity = 7, Grade = "RG", Scale = "1/144", ProductStatus = "Sale"
        });

        var e = events.Of<ProductCatalogChanged>().Single();
        Assert.Equal(created.Id, e.ProductId);
        Assert.Equal(("rg-nu", 3, (int?)2, 900_000m, (decimal?)850_000m), (e.Slug, e.CategoryId, e.BrandId, e.Price, e.SalePrice));
        Assert.Equal(("RG", "1/144", "Sale"), (e.Grade, e.Scale, e.ProductStatus));
        Assert.Equal(7, e.InitialStock);
        Assert.False(e.IsDeleted);
    }

    [Fact]
    public async Task SoftDeleteProduct_PublishesDeletedEvent()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        var events = new RecordingEvents();

        Assert.True(await new ProductService(uow, new FakeFileStorage(), events).SoftDeleteAsync(p.Id));

        Assert.True(events.Of<ProductCatalogChanged>().Single(x => x.ProductId == p.Id).IsDeleted);
    }

    [Fact]
    public async Task Category_CreateUpdateDelete_PublishCategoryEvents()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var events = new RecordingEvents();
        var svc = new CategoryService(uow, events);

        var c = await svc.CreateAsync(new SaveCategoryDto { Title = "Figure", Slug = "figure", Position = 2, IsActive = true });
        await svc.UpdateAsync(c.Id, new SaveCategoryDto { Title = "Figure tĩnh", Slug = "figure", Position = 3, IsActive = true });
        Assert.True(await svc.DeleteAsync(c.Id));

        var list = events.Of<CategoryCatalogChanged>().ToList();
        Assert.Equal(3, list.Count);
        Assert.All(list, x => Assert.Equal(c.Id, x.CategoryId));
        Assert.Equal(("Figure", false), (list[0].Title, list[0].IsDeleted));
        Assert.Equal(("Figure tĩnh", 3), (list[1].Title, list[1].Position));
        Assert.True(list[2].IsDeleted);
    }

    [Fact]
    public async Task ApplySales_AddsAndSubtracts_NeverBelowZero()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var a = SeedProduct(ctx, sold: 3);
        var b = SeedProduct(ctx, sold: 1);
        var svc = new ProductService(uow, new FakeFileStorage(), new RecordingEvents());

        await svc.ApplySalesAsync(new Dictionary<int, int> { [a.Id] = 2, [b.Id] = -5, [999] = 4 });   // 999: không có → bỏ qua

        ctx.ChangeTracker.Clear();
        Assert.Equal(5, ctx.Products.Single(x => x.Id == a.Id).SoldCount);
        Assert.Equal(0, ctx.Products.Single(x => x.Id == b.Id).SoldCount);
    }

    [Fact]
    public async Task ApplyRating_KeepsRunningAverage_AndResetsWhenNoReviewsLeft()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx, rating: 4m, reviews: 1);
        var svc = new ProductService(uow, new FakeFileStorage(), new RecordingEvents());

        await svc.ApplyRatingAsync(p.Id, 5, +1);     // (4 + 5) / 2
        ctx.ChangeTracker.Clear();
        var after = ctx.Products.Single();
        Assert.Equal((4.5m, 2), (after.Rating, after.ReviewCount));

        await svc.ApplyRatingAsync(p.Id, 5, -1);     // ẩn đánh giá 5 sao → còn 4
        await svc.ApplyRatingAsync(p.Id, 4, -1);     // ẩn nốt → về 0
        ctx.ChangeTracker.Clear();
        var empty = ctx.Products.Single();
        Assert.Equal((0m, 0), (empty.Rating, empty.ReviewCount));
    }
}
