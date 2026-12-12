using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using IchiEShop.UserDirectory;

namespace IchiEShop.Test.Services;

/// <summary>Bình luận / hỏi đáp dưới sản phẩm: ai đăng nhập cũng viết được, shop trả lời, admin ẩn/hiện.</summary>
public class ProductCommentServiceTests
{
    private static (TestDbContext Ctx, ProductCommentService Svc, int ProductId) Setup()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var p = new CatalogProduct
        {
            Id = TestIds.Next(), Name = "Wing Gundam", Slug = "p-" + Guid.NewGuid().ToString("N")[..8], SKU = "S", CategoryId = 1, Price = 1000m, RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        foreach (var (id, name) in new[] { ("khach", (string?)"Nguyễn Văn Khách"), ("khach2", null), ("admin", "Quản trị") })
            ctx.Set<UserAccount>().Add(new UserAccount { Id = id, UserName = id + "@ichie.test", FullName = name, CreatedAt = DateTime.UtcNow });
        ctx.SaveChanges();
        return (ctx, new ProductCommentService(uow), p.Id);
    }

    private static CreateProductCommentDto Input(string content, int? parentId = null) => new() { Content = content, ParentId = parentId };

    [Fact]
    public async Task AnyCustomer_CanComment_WithoutBuying_AndShopReplies()
    {
        var (_, svc, pid) = Setup();
        var q = await svc.CreateAsync("khach", false, pid, Input("  Có kèm giá đỡ không shop?  "));
        var a = await svc.CreateAsync("admin", true, pid, Input("Có kèm bạn nhé.", q.Id));
        await svc.CreateAsync("khach", false, pid, Input("Cảm ơn shop", a.Id));   // trả lời một trả lời → vẫn dưới bình luận gốc

        var root = Assert.Single((await svc.GetByProductAsync(pid, 1, 10, "khach")).Items);
        Assert.Equal(("Có kèm giá đỡ không shop?", "Nguyễn Văn Khách", true, false), (root.Content, root.AuthorName, root.IsMine, root.IsShop));
        Assert.Equal(new[] { "Có kèm bạn nhé.", "Cảm ơn shop" }, root.Replies.Select(r => r.Content));
        Assert.Equal((ProductCommentService.ShopName, true, false), (root.Replies[0].AuthorName, root.Replies[0].IsShop, root.Replies[0].IsMine));
    }

    [Fact]
    public async Task BuyerBadge_OnlyForCompletedOrder_AndEmailIsMasked()
    {
        var (ctx, svc, pid) = Setup();
        foreach (var (user, status) in new[] { ("khach", "Completed"), ("khach2", "Pending") })
            ctx.Set<Order>().Add(new Order
            {
                OrderCode = "T-" + user, UserId = user, RecipientName = "T", RecipientPhone = "0900000000", ShippingAddress = "A", Subtotal = 1, GrandTotal = 1,
                OrderStatus = status, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8],
                Items = { new OrderItem { ProductId = pid, ProductName = "P", Quantity = 1, UnitPrice = 1 } }
            });
        ctx.SaveChanges();
        await svc.CreateAsync("khach", false, pid, Input("Đẹp lắm"));
        await svc.CreateAsync("khach2", false, pid, Input("Đang chờ hàng"));

        var items = (await svc.GetByProductAsync(pid, 1, 10, null)).Items;
        Assert.True(items.Single(c => c.Content == "Đẹp lắm").IsBuyer);
        var other = items.Single(c => c.Content == "Đang chờ hàng");
        Assert.False(other.IsBuyer);
        Assert.Equal("kha***", other.AuthorName);
        Assert.All(items, c => Assert.False(c.IsMine));
    }

    [Fact]
    public async Task Rejects_Duplicate_TooMany_WrongProduct_AndHiddenParent()
    {
        var (ctx, svc, pid) = Setup();
        var first = await svc.CreateAsync("khach", false, pid, Input("Còn hàng không?"));
        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("khach", false, pid, Input("Còn hàng không?")));
        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("khach", false, pid, Input(" a ")));
        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("khach", false, pid + 100_000, Input("Sản phẩm lạ")));

        Assert.True(await svc.SetStatusAsync(first.Id, "Hidden"));
        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("khach2", false, pid, Input("Trả lời tin ẩn", first.Id)));

        for (var i = 1; i < ProductCommentService.MaxPerHour; i++) await svc.CreateAsync("khach", false, pid, Input("Câu hỏi " + i));
        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync("khach", false, pid, Input("Thêm một câu")));
        Assert.Equal(ProductCommentService.MaxPerHour, ctx.Set<ProductComment>().Count());
    }

    [Fact]
    public async Task Delete_OnlyOwn_RemovesReplies()
    {
        var (ctx, svc, pid) = Setup();
        var q = await svc.CreateAsync("khach", false, pid, Input("Hỏi chút"));
        await svc.CreateAsync("admin", true, pid, Input("Dạ", q.Id));

        Assert.False(await svc.DeleteOwnAsync("khach2", pid, q.Id));
        Assert.True(await svc.DeleteOwnAsync("khach", pid, q.Id));
        Assert.Empty(ctx.Set<ProductComment>());
    }

    [Fact]
    public async Task Admin_WaitingFilter_And_HideRemovesThreadFromPublic()
    {
        var (_, svc, pid) = Setup();
        var answered = await svc.CreateAsync("khach", false, pid, Input("Câu đã trả lời"));
        await svc.CreateAsync("admin", true, pid, Input("Trả lời", answered.Id));
        var waiting = await svc.CreateAsync("khach2", false, pid, Input("Câu chưa trả lời"));

        var list = await svc.GetPagedAdminAsync(new ProductCommentQueryParams { Filter = "waiting" });
        var item = Assert.Single(list.Items);
        Assert.Equal((waiting.Id, true, "Wing Gundam"), (item.Id, item.Waiting, item.ProductName));

        await svc.CreateAsync("khach", false, pid, Input("Hỏi thêm", answered.Id));   // khách hỏi tiếp → chờ lại
        Assert.Equal(2, (await svc.GetPagedAdminAsync(new ProductCommentQueryParams { Filter = "waiting" })).TotalItems);

        await svc.SetStatusAsync(waiting.Id, "Hidden");
        Assert.DoesNotContain((await svc.GetByProductAsync(pid, 1, 10, null)).Items, c => c.Id == waiting.Id);
        Assert.Equal(waiting.Id, Assert.Single((await svc.GetPagedAdminAsync(new ProductCommentQueryParams { Filter = "hidden" })).Items).Id);
        Assert.Equal(1, (await svc.GetPagedAdminAsync(new ProductCommentQueryParams { Search = "đã trả lời" })).TotalItems);
        await Assert.ThrowsAsync<BusinessException>(() => svc.SetStatusAsync(waiting.Id, "Xoa"));
        Assert.False(await svc.SetStatusAsync(999_999, "Hidden"));
    }
}
