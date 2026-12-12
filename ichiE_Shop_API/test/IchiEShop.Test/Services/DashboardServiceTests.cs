using IchiEShop.UserDirectory;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class DashboardServiceTests
{
    private static readonly DateTime Now = new(2026, 9, 15, 10, 0, 0);

    private static DashboardService Svc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow)
    {
        var revenue = new RevenueService(uow);
        return new DashboardService(uow, revenue, new OrderService(uow, new CouponService(uow), new RecordingEvents()));
    }

    private static CatalogCategory SeedCategory(TestDbContext ctx, string title, int position)
    {
        var c = new CatalogCategory { Id = TestIds.Next(), Title = title, Slug = title.ToLower(), Position = position, IsActive = true };
        ctx.Set<CatalogCategory>().Add(c);
        ctx.SaveChanges();
        return c;
    }

    private static CatalogProduct SeedProduct(TestDbContext ctx, int categoryId, int stock, bool deleted = false)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(),
            Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = categoryId, Price = 1000m,
            StockQuantity = stock, IsDeleted = deleted, RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static Order SeedOrder(TestDbContext ctx, string status, DateTime createdAt, decimal total = 100_000m, params CatalogProduct[] products)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var o = new Order
        {
            OrderCode = "T-" + uid, RecipientName = "Khách " + uid, RecipientPhone = "0900000000", ShippingAddress = "Addr",
            Subtotal = total, GrandTotal = total, OrderStatus = status, CreatedAt = createdAt, RowVersion = new byte[8],
            Items = products.Select(p => new OrderItem { ProductId = p.Id, ProductName = p.Name, Quantity = 1, UnitPrice = 1000m }).ToList()
        };
        ctx.Set<Order>().Add(o);
        ctx.SaveChanges();
        return o;
    }

    [Fact]
    public async Task Summary_ProductsInStock_And_LowStock_IgnoreSoftDeleted()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var cat = SeedCategory(ctx, "Gundam", 1);
        SeedProduct(ctx, cat.Id, stock: 20);
        SeedProduct(ctx, cat.Id, stock: DashboardService.LowStockThreshold);       // sắp hết (đúng ngưỡng)
        SeedProduct(ctx, cat.Id, stock: 1);                                        // sắp hết
        SeedProduct(ctx, cat.Id, stock: 0);                                        // hết hàng: không tính là còn bán
        SeedProduct(ctx, cat.Id, stock: 2, deleted: true);                         // đã xóa mềm

        var s = await Svc(uow).GetSummaryAsync(includeRevenue: false, Now);

        Assert.Equal(3, s.ProductsInStock);
        Assert.Equal(2, s.LowStockProducts);
        Assert.Equal(DashboardService.LowStockThreshold, s.LowStockThreshold);
    }

    [Fact]
    public async Task Summary_PendingOrders_And_OrdersToday()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, "Pending", Now.AddHours(-1));
        SeedOrder(ctx, "Pending", Now.AddDays(-3));
        SeedOrder(ctx, "Confirmed", Now.AddHours(-2));
        SeedOrder(ctx, "Completed", Now.AddDays(-1));

        var s = await Svc(uow).GetSummaryAsync(false, Now);

        Assert.Equal(2, s.PendingOrders);
        Assert.Equal(2, s.OrdersToday);       // Pending hôm nay + Confirmed hôm nay
    }

    [Fact]
    public async Task Summary_Revenue_OnlyForAdmin_AndOnlyCurrentMonthCompleted()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, "Completed", new DateTime(2026, 9, 3), 1_000_000m);
        SeedOrder(ctx, "Completed", new DateTime(2026, 9, 9), 500_000m);
        SeedOrder(ctx, "Completed", new DateTime(2026, 8, 20), 9_000_000m);     // tháng trước
        SeedOrder(ctx, "Cancelled", new DateTime(2026, 9, 4), 7_000_000m);

        var admin = await Svc(uow).GetSummaryAsync(includeRevenue: true, Now);
        var staff = await Svc(uow).GetSummaryAsync(includeRevenue: false, Now);

        Assert.Equal(1_500_000m, admin.RevenueThisMonth);
        Assert.Equal(2, admin.CompletedOrdersThisMonth);
        Assert.Null(staff.RevenueThisMonth);
        Assert.Null(staff.CompletedOrdersThisMonth);
    }

    [Fact]
    public async Task Summary_Customers_CountsOnlyCustomerRole_AndNewInLast30Days()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        // Tài khoản ở Identity service; dashboard đếm trên bản sao UserDirectory của Core (microservice G2).
        UserAccount U(string id, string role, DateTime created) => new() { Id = id, UserName = id, Role = role, CreatedAt = created };
        ctx.Set<UserAccount>().AddRange(U("c1", "Customer", Now.AddDays(-5)), U("c2", "Customer", Now.AddDays(-40)),
            U("c3", "Customer", Now.AddDays(-1)), U("a1", "Admin", Now.AddDays(-2)));
        ctx.SaveChanges();

        var s = await Svc(uow).GetSummaryAsync(false, Now);

        Assert.Equal(3, s.Customers);
        Assert.Equal(2, s.NewCustomers30Days);
    }

    [Fact]
    public async Task Summary_CategoryShares_PercentOfNonCancelledOrdersContainingCategory()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var gundam = SeedCategory(ctx, "Gundam", 1);
        var figure = SeedCategory(ctx, "Figure", 2);
        var empty = SeedCategory(ctx, "Phụ kiện", 3);
        var g = SeedProduct(ctx, gundam.Id, 10);
        var f = SeedProduct(ctx, figure.Id, 10);
        SeedOrder(ctx, "Completed", Now, 1, g, f);         // chứa cả 2 nhóm
        SeedOrder(ctx, "Pending", Now, 1, g);
        SeedOrder(ctx, "Pending", Now, 1, g, g);           // 2 dòng cùng nhóm vẫn chỉ tính 1 đơn
        SeedOrder(ctx, "Completed", Now, 1, f);
        SeedOrder(ctx, "Cancelled", Now, 1, f);            // đơn hủy bị loại khỏi cả tử lẫn mẫu

        var shares = (await Svc(uow).GetSummaryAsync(false, Now)).CategoryShares;

        Assert.Equal(3, shares.Count);
        Assert.Equal("Gundam", shares[0].Title);
        Assert.Equal(75, shares[0].Percent);               // 3/4 đơn
        Assert.Equal(50, shares.Single(x => x.Title == "Figure").Percent);   // 2/4 đơn
        Assert.Equal(0, shares.Single(x => x.CategoryId == empty.Id).Percent);
        Assert.True(shares.Sum(x => x.Percent) > 100);      // tổng có thể vượt 100 — đúng ngữ nghĩa
    }

    [Fact]
    public async Task Summary_CategoryShares_EmptyDatabase_AllZero_NoDivideByZero()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedCategory(ctx, "Gundam", 1);

        var shares = (await Svc(uow).GetSummaryAsync(false, Now)).CategoryShares;

        Assert.Equal(0, Assert.Single(shares).Percent);
    }

    [Fact]
    public async Task Summary_RecentOrders_NewestFirst_MaxFive()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        for (var i = 0; i < 7; i++) SeedOrder(ctx, "Pending", Now.AddHours(-i));

        var recent = (await Svc(uow).GetSummaryAsync(false, Now)).RecentOrders;

        Assert.Equal(5, recent.Count);
        Assert.True(recent.Zip(recent.Skip(1)).All(p => p.First.CreatedAt >= p.Second.CreatedAt));
    }

    [Fact]
    public async Task Notifications_CountOnlyItemsWaitingForAdmin()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, "Pending", Now);
        SeedOrder(ctx, "Pending", Now);
        SeedOrder(ctx, "Completed", Now);
        ctx.Set<ContactRequest>().AddRange(
            new ContactRequest { FullName = "A", Message = "m", Status = "New", CreatedAt = Now },
            new ContactRequest { FullName = "B", Message = "m", Status = "Resolved", CreatedAt = Now });
        ctx.Set<BlogPost>().Add(new BlogPost { Title = "t", Slug = "t", Status = "Pending", Source = "Community", CreatedAt = Now });
        ctx.Set<ConsignmentItem>().Add(new ConsignmentItem { Name = "n", Condition = "good", Status = "PendingPricing", CreatedAt = Now });
        ProductComment Comment(string text, bool shop = false, string status = "Approved") =>
            new() { ProductId = 1, UserId = "u", AuthorName = "A", Content = text, IsShop = shop, Status = status, CreatedAt = Now };
        var answered = Comment("đã trả lời");
        answered.Replies.Add(Comment("dạ", shop: true));
        ctx.Set<ProductComment>().AddRange(Comment("chưa trả lời"), answered, Comment("đã ẩn", status: "Hidden"));
        ctx.SaveChanges();

        var n = await Svc(uow).GetNotificationsAsync();

        Assert.Equal(2, n.PendingOrders);
        Assert.Equal(1, n.NewContacts);
        Assert.Equal(1, n.PendingPosts);
        Assert.Equal(1, n.PendingConsignments);
        Assert.Equal(1, n.WaitingComments);
        Assert.Equal(6, n.Total);
    }
}
