using IchiEShop.UserDirectory;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class ReviewServiceTests
{
    private static CatalogProduct SeedProduct(TestDbContext ctx)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(),
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1, Price = 1000m, StockQuantity = 5,
            RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static void SeedUser(TestDbContext ctx, string id, string? fullName = "Nguyễn Văn Khách")
    {
        ctx.Set<UserAccount>().Add(new UserAccount { Id = id, UserName = id + "@ichie.test", FullName = fullName, CreatedAt = DateTime.UtcNow });
        ctx.SaveChanges();
    }

    private static void SeedOrder(TestDbContext ctx, string userId, string status, params CatalogProduct[] products)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        ctx.Set<Order>().Add(new Order
        {
            OrderCode = "T-" + uid, UserId = userId, RecipientName = "T", RecipientPhone = "0900000000", ShippingAddress = "A",
            Subtotal = 1, GrandTotal = 1, OrderStatus = status, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8],
            Items = products.Select(p => new OrderItem { ProductId = p.Id, ProductName = p.Name, Quantity = 1, UnitPrice = 1 }).ToList()
        });
        ctx.SaveChanges();
    }

    private static CreateReviewDto Input(int productId, int rating = 5, string content = "Sản phẩm rất đẹp") =>
        new() { ProductId = productId, Rating = rating, Content = content };

    [Fact]
    public async Task Purchaser_WithCompletedOrder_CanReview_NameComesFromAccount()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        SeedUser(ctx, "u1");
        SeedOrder(ctx, "u1", "Completed", p);
        var svc = new ReviewService(uow, new RecordingEvents());

        var review = await svc.CreateAsync("u1", Input(p.Id, 4, "  Đóng gói kỹ  "));

        Assert.Equal("Nguyễn Văn Khách", review.AuthorName);
        Assert.Equal(4, review.Rating);
        Assert.Equal("Đóng gói kỹ", review.Content);
        Assert.Single(await svc.GetByProductAsync(p.Id));
        Assert.Equal("u1", ctx.Set<Review>().Single().UserId);
    }

    [Fact]
    public async Task NameFallsBackToMaskedUserName_WhenNoFullName()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        SeedUser(ctx, "u1", fullName: null);
        SeedOrder(ctx, "u1", "Completed", p);

        var review = await new ReviewService(uow, new RecordingEvents()).CreateAsync("u1", Input(p.Id));

        Assert.Equal("u1***", review.AuthorName);   // tên đăng nhập là email → không lộ ra trang công khai
    }

    [Theory]
    [InlineData("Pending")]
    [InlineData("Confirmed")]
    [InlineData("Delivering")]
    [InlineData("Cancelled")]
    public async Task OrderNotCompleted_CannotReview(string status)
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        SeedUser(ctx, "u1");
        SeedOrder(ctx, "u1", status, p);
        var svc = new ReviewService(uow, new RecordingEvents());

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("u1", Input(p.Id)));
        Assert.False((await svc.CheckEligibilityAsync("u1", p.Id)).CanReview);
    }

    [Fact]
    public async Task NeverBought_OrBoughtOnlyOtherProduct_OrSomeoneElsesOrder_CannotReview()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var bought = SeedProduct(ctx);
        var other = SeedProduct(ctx);
        SeedUser(ctx, "buyer");
        SeedUser(ctx, "stranger");
        SeedOrder(ctx, "buyer", "Completed", bought);
        var svc = new ReviewService(uow, new RecordingEvents());

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("buyer", Input(other.Id)));      // mua SP khác
        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("stranger", Input(bought.Id))); // đơn của người khác
        Assert.True((await svc.CheckEligibilityAsync("buyer", bought.Id)).CanReview);
    }

    [Fact]
    public async Task OnlyOneReviewPerUserPerProduct_EvenIfHidden()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        SeedUser(ctx, "u1");
        SeedOrder(ctx, "u1", "Completed", p);
        var svc = new ReviewService(uow, new RecordingEvents());
        await svc.CreateAsync("u1", Input(p.Id));

        var eligibility = await svc.CheckEligibilityAsync("u1", p.Id);
        Assert.False(eligibility.CanReview);
        Assert.Contains("đã đánh giá", eligibility.Reason);

        var r = ctx.Set<Review>().Single();
        r.Status = "Hidden";          // admin ẩn đánh giá → vẫn không cho gửi lại để lách kiểm duyệt
        ctx.SaveChanges();
        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("u1", Input(p.Id)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public async Task RatingOutsideOneToFive_IsRejected_NotClamped(int rating)
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        SeedUser(ctx, "u1");
        SeedOrder(ctx, "u1", "Completed", p);

        await Assert.ThrowsAsync<BusinessException>(() => new ReviewService(uow, new RecordingEvents()).CreateAsync("u1", Input(p.Id, rating)));
        Assert.Empty(ctx.Set<Review>());
    }

    [Fact]
    public async Task EmptyOrTooShortContent_IsRejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = SeedProduct(ctx);
        SeedUser(ctx, "u1");
        SeedOrder(ctx, "u1", "Completed", p);
        var svc = new ReviewService(uow, new RecordingEvents());

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("u1", Input(p.Id, 5, "  ")));
        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("u1", Input(p.Id, 5, "ok")));
    }

    [Fact]
    public async Task UnknownProduct_IsRejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedUser(ctx, "u1");

        var svc = new ReviewService(uow, new RecordingEvents());

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("u1", Input(9999)));
        Assert.Equal("Sản phẩm không tồn tại.", (await svc.CheckEligibilityAsync("u1", 9999)).Reason);
    }
}
