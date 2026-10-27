using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class OrderAccessTests
{
    private static Order SeedOrder(TestDbContext ctx, string code, string? userId, string phone)
    {
        var o = new Order
        {
            OrderCode = code, UserId = userId, RecipientName = "Test", RecipientPhone = phone, ShippingAddress = "Addr",
            Subtotal = 1, GrandTotal = 1, OrderStatus = "Pending", CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        ctx.Set<Order>().Add(o);
        ctx.SaveChanges();
        return o;
    }

    private static OrderService Svc(IchiEShop.Infrastructure.Repositories.UnitOfWork uow) => new(uow, new CouponService(uow), new RecordingEvents());

    [Fact]
    public async Task Staff_SeesAnyOrder()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, "A1", "owner", "0909123456");

        Assert.NotNull(await Svc(uow).GetByCodeAsync("A1", new OrderViewer("staff-id", IsStaff: true)));
    }

    [Fact]
    public async Task Owner_SeesOwnOrder_OtherUserDoesNot()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, "A1", "owner", "0909123456");
        var svc = Svc(uow);

        Assert.NotNull(await svc.GetByCodeAsync("A1", new OrderViewer("owner", false)));
        Assert.Null(await svc.GetByCodeAsync("A1", new OrderViewer("someone-else", false)));
    }

    [Fact]
    public async Task Anonymous_NeedsMatchingPhone_ForMemberAndGuestOrders()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, "GUEST", null, "0909 123 456");
        SeedOrder(ctx, "MEMBER", "owner", "0909123456");
        var svc = Svc(uow);

        Assert.Null(await svc.GetByCodeAsync("GUEST", new OrderViewer(null, false)));                      // không có SĐT
        Assert.Null(await svc.GetByCodeAsync("GUEST", new OrderViewer(null, false, "0909123457")));       // sai 1 số
        Assert.NotNull(await svc.GetByCodeAsync("GUEST", new OrderViewer(null, false, "0909-123-456")));   // đúng, khác định dạng
        Assert.NotNull(await svc.GetByCodeAsync("MEMBER", new OrderViewer(null, false, "0909123456")));
    }

    [Theory]
    [InlineData("+84909123456", "0909123456", true)]
    [InlineData("84909123456", "0909 123 456", true)]
    [InlineData("0909123456", "(0909) 123-456", true)]
    [InlineData("0909123456", "0909123457", false)]
    [InlineData("0909123456", "", false)]
    [InlineData("0909123456", null, false)]
    [InlineData("1234567", "1234567", false)]        // quá ngắn (<8 chữ số) không được coi là bằng chứng
    public async Task PhoneMatching_IgnoresFormatting_ButRejectsShortOrEmpty(string orderPhone, string? given, bool expected)
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, "P1", null, orderPhone);

        var result = await Svc(uow).GetByCodeAsync("P1", new OrderViewer(null, false, given));

        Assert.Equal(expected, result is not null);
    }

    [Fact]
    public async Task UnknownCode_ReturnsNull_ForEveryone()
    {
        var (_, uow) = TestUnitOfWork.Create();

        Assert.Null(await Svc(uow).GetByCodeAsync("NOPE", new OrderViewer(null, IsStaff: true)));
    }
}
