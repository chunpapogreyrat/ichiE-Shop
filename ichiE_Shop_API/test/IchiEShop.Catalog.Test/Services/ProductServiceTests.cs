using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Domain;
using IchiEShop.Catalog.Application.Services;
using IchiEShop.Catalog.Test.TestSupport;

namespace IchiEShop.Catalog.Test.Services;

/// <summary>Lọc/sắp/phân trang sản phẩm chạy thật trên server (Sprint B2, vá R10: trang Sản phẩm trước đây
/// tải 100 sản phẩm rồi lọc bằng JS phía client, sai khi vượt quá 100 sản phẩm).</summary>
public class ProductServiceTests
{
    private static ProductService Svc(IchiEShop.Catalog.Infrastructure.Persistence.UnitOfWork uow) =>
        new(uow, new FakeFileStorage(), new RecordingEvents());

    private static Product Seed(CatalogTestDb ctx, string name, int categoryId, decimal price,
        int? brandId = null, int? seriesId = null, string? status = "Available",
        string? grade = null, string? scale = null, decimal? salePrice = null,
        decimal rating = 0m, int reviewCount = 0, bool deleted = false, int soldCount = 0)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new Product
        {
            Name = name, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = categoryId,
            BrandId = brandId, SeriesId = seriesId, Price = price, SalePrice = salePrice,
            ProductStatus = status ?? "Available", Grade = grade, Scale = scale,
            Rating = rating, ReviewCount = reviewCount, SoldCount = soldCount, StockQuantity = 10,
            IsDeleted = deleted, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Set<Product>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    // ───────────────────────── GetPagedAsync — lọc ─────────────────────────

    [Fact]
    public async Task GetPagedAsync_FiltersByBrandAndSeries()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "A", 1, 100m, brandId: 1, seriesId: 10);
        Seed(ctx, "B", 1, 100m, brandId: 2, seriesId: 10);
        Seed(ctx, "C", 1, 100m, brandId: 1, seriesId: 20);
        var svc = Svc(uow);

        var byBrand = await svc.GetPagedAsync(new ProductQueryParams { BrandId = 1 });
        Assert.Equal(2, byBrand.TotalItems);
        Assert.All(byBrand.Items, i => Assert.Contains(i.Name, new[] { "A", "C" }));

        var bySeries = await svc.GetPagedAsync(new ProductQueryParams { SeriesId = 10 });
        Assert.Equal(2, bySeries.TotalItems);

        var byBoth = await svc.GetPagedAsync(new ProductQueryParams { BrandId = 1, SeriesId = 10 });
        Assert.Equal(1, byBoth.TotalItems);
        Assert.Equal("A", byBoth.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_SearchMatchesSeriesNameAndEveryWord()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        ctx.Set<Category>().Add(new Category { Id = 71, Title = "Gunpla", Slug = "g71", Code = "g71" });
        ctx.Set<Series>().Add(new Series { Id = 72, Name = "Gundam SEED", Slug = "gs72" });
        ctx.SaveChanges();
        Seed(ctx, "Blockcross Wing Zero", 71, 100m, seriesId: 72);
        Seed(ctx, "Gundam Head Collection", 71, 100m);
        var svc = Svc(uow);

        Assert.Equal("Blockcross Wing Zero", Assert.Single((await svc.GetPagedAsync(new ProductQueryParams { Search = " Gundam  SEED " })).Items).Name);
        Assert.Equal(2, (await svc.GetPagedAsync(new ProductQueryParams { Search = "Gundam" })).TotalItems);
        Assert.Equal(0, (await svc.GetPagedAsync(new ProductQueryParams { Search = "Gundam Pokemon" })).TotalItems);
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByStatus()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "Available1", 1, 100m, status: "Available");
        Seed(ctx, "Sale1", 1, 100m, status: "Sale");
        Seed(ctx, "PreOrder1", 1, 100m, status: "PreOrder");
        var svc = Svc(uow);

        var result = await svc.GetPagedAsync(new ProductQueryParams { Status = "Sale" });

        Assert.Equal(1, result.TotalItems);
        Assert.Equal("Sale1", result.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByGradeAndScale_CaseInsensitive()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "Dx1", 1, 100m, grade: "DX", scale: "1/144");
        Seed(ctx, "Std1", 1, 100m, grade: "Standard", scale: "Non-scale");
        var svc = Svc(uow);

        var byGrade = await svc.GetPagedAsync(new ProductQueryParams { Grade = "dx" });   // link từ trang chủ dùng chữ thường
        Assert.Equal(1, byGrade.TotalItems);
        Assert.Equal("Dx1", byGrade.Items[0].Name);

        var byScale = await svc.GetPagedAsync(new ProductQueryParams { Scale = "non-scale" });
        Assert.Equal(1, byScale.TotalItems);
        Assert.Equal("Std1", byScale.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByPriceRange_UsesSalePriceWhenPresent()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "Cheap", 1, 400_000m);                                   // giá hiệu lực 400k
        Seed(ctx, "MidNoSale", 1, 1_000_000m);                             // giá hiệu lực 1tr
        Seed(ctx, "MidWithSale", 1, 2_000_000m, salePrice: 900_000m);      // giá hiệu lực 900k (đang sale)
        Seed(ctx, "Expensive", 1, 2_000_000m);                             // giá hiệu lực 2tr
        var svc = Svc(uow);

        // Bucket "500.000đ - 1.500.000đ" của #productPrice: cả hai sản phẩm giữa (kể cả hàng đang sale) phải khớp.
        var mid = await svc.GetPagedAsync(new ProductQueryParams { MinPrice = 500_000m, MaxPrice = 1_500_000m });
        Assert.Equal(2, mid.TotalItems);
        Assert.All(mid.Items, i => Assert.Contains(i.Name, new[] { "MidNoSale", "MidWithSale" }));

        var under500 = await svc.GetPagedAsync(new ProductQueryParams { MaxPrice = 499_999m });
        Assert.Equal(1, under500.TotalItems);
        Assert.Equal("Cheap", under500.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_SoftDeletedProducts_AreExcluded()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "Alive", 1, 100m);
        Seed(ctx, "Deleted", 1, 100m, deleted: true);
        var svc = Svc(uow);

        var result = await svc.GetPagedAsync(new ProductQueryParams());

        Assert.Equal(1, result.TotalItems);
        Assert.Equal("Alive", result.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_CombinesMultipleFilters_Narrowing()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "Match", 1, 100m, brandId: 1, status: "Sale", grade: "DX");
        Seed(ctx, "WrongBrand", 1, 100m, brandId: 2, status: "Sale", grade: "DX");
        Seed(ctx, "WrongStatus", 1, 100m, brandId: 1, status: "Available", grade: "DX");
        var svc = Svc(uow);

        var result = await svc.GetPagedAsync(new ProductQueryParams { BrandId = 1, Status = "Sale", Grade = "DX" });

        Assert.Equal(1, result.TotalItems);
        Assert.Equal("Match", result.Items[0].Name);
    }

    // ───────────────────────── GetPagedAsync — sắp xếp & phân trang ─────────────────────────

    [Fact]
    public async Task GetPagedAsync_SortsByRating_ThenByReviewCount()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "Low", 1, 100m, rating: 3.0m, reviewCount: 50);
        Seed(ctx, "HighFewReviews", 1, 100m, rating: 4.8m, reviewCount: 2);
        Seed(ctx, "HighManyReviews", 1, 100m, rating: 4.8m, reviewCount: 20);
        var svc = Svc(uow);

        var result = await svc.GetPagedAsync(new ProductQueryParams { Sort = "rating", PageSize = 10 });

        Assert.Equal(new[] { "HighManyReviews", "HighFewReviews", "Low" }, result.Items.Select(i => i.Name));
    }

    [Fact]
    public async Task GetPagedAsync_SortsByEffectivePrice_NotListPrice()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "ListLowActualHigh", 1, 200_000m);
        Seed(ctx, "ListHighActualLow", 1, 900_000m, salePrice: 100_000m);
        var svc = Svc(uow);

        var asc = await svc.GetPagedAsync(new ProductQueryParams { Sort = "price_asc", PageSize = 10 });

        Assert.Equal(new[] { "ListHighActualLow", "ListLowActualHigh" }, asc.Items.Select(i => i.Name));
    }

    [Fact]
    public async Task GetPagedAsync_PageSizeOutOfRange_FallsBackTo12()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        for (var i = 0; i < 3; i++) Seed(ctx, "P" + i, 1, 100m);
        var svc = Svc(uow);

        var tooBig = await svc.GetPagedAsync(new ProductQueryParams { PageSize = 500 });
        Assert.Equal(12, tooBig.PageSize);

        var zero = await svc.GetPagedAsync(new ProductQueryParams { PageSize = 0 });
        Assert.Equal(12, zero.PageSize);
    }

    [Fact]
    public async Task GetPagedAsync_PageBelowOne_FallsBackToFirstPage()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "Only", 1, 100m);
        var svc = Svc(uow);

        var result = await svc.GetPagedAsync(new ProductQueryParams { Page = 0 });

        Assert.Equal(1, result.Page);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task GetPagedAsync_SecondPage_ReturnsRemainder()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        for (var i = 0; i < 8; i++) Seed(ctx, "P" + i, 1, 100m);
        var svc = Svc(uow);

        var page1 = await svc.GetPagedAsync(new ProductQueryParams { PageSize = 6, Page = 1, Sort = "newest" });
        var page2 = await svc.GetPagedAsync(new ProductQueryParams { PageSize = 6, Page = 2, Sort = "newest" });

        Assert.Equal(8, page1.TotalItems);
        Assert.Equal(6, page1.Items.Count);
        Assert.Equal(2, page2.Items.Count);
        Assert.Empty(page1.Items.Select(i => i.Name).Intersect(page2.Items.Select(i => i.Name)));   // hai trang không trùng sản phẩm
    }

    // ───────────────────────── Bộ lọc kiểu Shopee: "từ N sao trở lên" + sắp theo bán chạy ─────────────────────────

    [Fact]
    public async Task GetPagedAsync_FiltersByMinRating_Inclusive()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "Three", 1, 100m, rating: 3.0m);
        Seed(ctx, "Four", 1, 100m, rating: 4.0m);
        Seed(ctx, "FourEight", 1, 100m, rating: 4.8m);
        var svc = Svc(uow);

        var result = await svc.GetPagedAsync(new ProductQueryParams { MinRating = 4m });

        Assert.Equal(2, result.TotalItems);   // đúng 4.0 cũng tính ("từ 4 sao trở lên")
        Assert.All(result.Items, i => Assert.Contains(i.Name, new[] { "Four", "FourEight" }));
    }

    [Fact]
    public async Task GetPagedAsync_SortsByBestseller_SoldCountDescending()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "Slow", 1, 100m, soldCount: 2);
        Seed(ctx, "Hot", 1, 100m, soldCount: 90);
        Seed(ctx, "Mid", 1, 100m, soldCount: 30);
        var svc = Svc(uow);

        var result = await svc.GetPagedAsync(new ProductQueryParams { Sort = "bestseller", PageSize = 10 });

        Assert.Equal(new[] { "Hot", "Mid", "Slow" }, result.Items.Select(i => i.Name));
    }

    // ───────────────────────── GetFacetsAsync ─────────────────────────

    [Fact]
    public async Task GetFacetsAsync_ReturnsDistinctSortedValues_ExcludingNullEmptyAndDeleted()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        Seed(ctx, "A", 1, 100m, grade: "DX", scale: "1/144");
        Seed(ctx, "B", 1, 100m, grade: "DX", scale: "1/144");           // trùng — chỉ tính 1 lần
        Seed(ctx, "C", 1, 100m, grade: "Standard", scale: "Non-scale");
        Seed(ctx, "D", 1, 100m, grade: null, scale: null);              // không có grade/scale — không tính
        Seed(ctx, "E", 1, 100m, grade: "Deleted", scale: "Deleted", deleted: true);
        var svc = Svc(uow);

        var facets = await svc.GetFacetsAsync();

        Assert.Equal(new[] { "DX", "Standard" }, facets.Grades);
        Assert.Equal(new[] { "1/144", "Non-scale" }, facets.Scales);
    }

    [Fact]
    public async Task GetFacetsAsync_EmptyCatalog_ReturnsEmptyLists()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = Svc(uow);

        var facets = await svc.GetFacetsAsync();

        Assert.Empty(facets.Grades);
        Assert.Empty(facets.Scales);
    }
}
