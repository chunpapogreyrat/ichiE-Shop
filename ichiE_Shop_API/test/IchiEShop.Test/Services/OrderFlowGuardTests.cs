using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Contracts.Ordering;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>
/// Các chốt chặn của luồng đặt hàng: bấm đặt hai lần, mã giảm giá vừa hết hiệu lực, lùi trạng thái, ghi chú dài, báo khách khi
/// đơn bị hủy, và tự hủy đơn trả trước quá hạn.
/// </summary>
public class OrderFlowGuardTests
{
    private static readonly SePayOptions WithSePay = new() { ApiToken = "t", Bank = "MBBank", AccountNumber = "1" };

    private sealed record Ctx(TestDbContext Db, OrderService Orders, RecordingEvents Events)
    {
        public IEnumerable<OrderMailRequested> Mails => Events.Of<OrderMailRequested>();
        public Order Order => Db.Set<Order>().Single();
    }

    private static Ctx Create(int expireHours = 24, SePayOptions? sePay = null)
    {
        var (db, uow) = TestUnitOfWork.Create();
        var events = new RecordingEvents();
        var policy = new UnpaidOrderPolicy(new OrderOptions { UnpaidExpireHours = expireHours }, sePay ?? WithSePay);
        return new Ctx(db, new OrderService(uow, new CouponService(uow), events, policy), events);
    }

    private static CreateOrderDto Dto(Ctx c, string payment = "COD", string? coupon = null, string? requestId = null)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var product = new CatalogProduct
        {
            Id = TestIds.Next(), Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = 100_000m, StockQuantity = 10, RowVersion = new byte[8]
        };
        c.Db.Set<CatalogProduct>().Add(product);
        c.Db.SaveChanges();
        return new CreateOrderDto
        {
            UserId = "u1", RecipientName = "Test", RecipientPhone = "0900000000", ShippingAddress = "Addr",
            PaymentMethod = payment, CouponCode = coupon, RequestId = requestId,
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        };
    }

    private static Coupon SeedCoupon(Ctx c, int? limit = null, int used = 0)
    {
        var coupon = new Coupon
        {
            Code = "OFF10", DiscountType = "Amount", DiscountValue = 10_000m, Status = "Active",
            UsageLimit = limit, UsedCount = used, CreatedAt = DateTime.UtcNow, RowVersion = new byte[8]
        };
        c.Db.Set<Coupon>().Add(coupon);
        c.Db.SaveChanges();
        return coupon;
    }

    // ───────────── Bấm "Đặt hàng" hai lần ─────────────

    [Fact]
    public async Task SameRequestId_ReturnsFirstOrder_NothingCountedTwice()
    {
        var c = Create();
        var coupon = SeedCoupon(c);
        var dto = Dto(c, coupon: "OFF10", requestId: Guid.NewGuid().ToString("N"));

        var first = await c.Orders.CreateAsync(dto);
        var second = await c.Orders.CreateAsync(dto);

        Assert.Equal(first.OrderCode, second.OrderCode);
        Assert.Equal(first.GrandTotal, second.GrandTotal);
        Assert.Single(second.Items);
        Assert.Single(c.Db.Set<Order>());
        Assert.Equal(1, coupon.UsedCount);
        Assert.Single(c.Events.Of<OrderPlaced>());
        Assert.Single(c.Mails);
    }

    [Fact]
    public async Task DifferentOrMissingRequestId_CreatesSeparateOrders()
    {
        var c = Create();
        var dto = Dto(c);
        await c.Orders.CreateAsync(dto);
        await c.Orders.CreateAsync(dto);   // không gửi mã (client cũ): vẫn đặt được như trước
        dto.RequestId = Guid.NewGuid().ToString("N");
        await c.Orders.CreateAsync(dto);
        dto.RequestId = Guid.NewGuid().ToString("N");
        await c.Orders.CreateAsync(dto);

        Assert.Equal(4, c.Db.Set<Order>().Count());
    }

    // ───────────── Mã giảm giá vừa hết hiệu lực ─────────────

    [Fact]
    public async Task CouponNoLongerValid_StopsOrder_AndSaysWhy()
    {
        var c = Create();
        SeedCoupon(c, limit: 1, used: 1);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => c.Orders.CreateAsync(Dto(c, coupon: "OFF10")));

        Assert.Contains("hết lượt", ex.Message);
        Assert.Empty(c.Db.Set<Order>());
        Assert.Empty(c.Events.Published);
    }

    // ───────────── Các bước trạng thái ─────────────

    [Theory]
    [InlineData("Pending", "Confirmed,Delivering,Completed,Cancelled")]
    [InlineData("Confirmed", "Delivering,Completed,Cancelled")]
    [InlineData("Delivering", "Completed,Cancelled")]
    [InlineData("Completed", "")]
    [InlineData("Cancelled", "")]
    public void NextStatuses_OnlyForward_FinalStatusesHaveNone(string from, string expected) =>
        Assert.Equal(expected, string.Join(",", OrderStatuses.NextOf(from)));

    [Theory]
    [InlineData("Completed", "Pending")]
    [InlineData("Completed", "Cancelled")]
    [InlineData("Delivering", "Confirmed")]
    [InlineData("Confirmed", "Pending")]
    public async Task InvalidStatusChange_IsRejected_NothingReleased(string from, string to)
    {
        var c = Create();
        var order = await c.Orders.CreateAsync(Dto(c));
        await c.Orders.UpdateStatusAsync(order.OrderCode, from, null);
        var published = c.Events.Published.Count;

        await Assert.ThrowsAsync<BusinessException>(() => c.Orders.UpdateStatusAsync(order.OrderCode, to, null));

        Assert.Equal(from, c.Order.OrderStatus);
        Assert.Equal(published, c.Events.Published.Count);
    }

    [Fact]
    public async Task SameStatusAgain_AddsNoHistoryAndNoMail()
    {
        var c = Create();
        var order = await c.Orders.CreateAsync(Dto(c));
        await c.Orders.UpdateStatusAsync(order.OrderCode, "Confirmed", null);
        var (histories, mails) = (c.Order.Histories.Count, c.Mails.Count());

        var again = await c.Orders.UpdateStatusAsync(order.OrderCode, "confirmed", null);

        Assert.Equal("Confirmed", again!.OrderStatus);
        Assert.Equal((histories, mails), (c.Order.Histories.Count, c.Mails.Count()));
    }

    // ───────────── Ghi chú dài ─────────────

    [Fact]
    public void HistoryNote_IsCutToColumnSize()
    {
        Assert.Equal(new string('a', 500), new OrderStatusHistory { Note = new string('a', 500) }.Note);
        var cut = new OrderStatusHistory { Note = new string('a', 501) }.Note!;
        Assert.Equal(500, cut.Length);
        Assert.EndsWith("…", cut);
        Assert.Null(new OrderStatusHistory { Note = null }.Note);
    }

    // ───────────── Báo khách khi đơn bị hủy / đã nhận tiền ─────────────

    [Fact]
    public async Task OutOfStock_MailsCustomer_Once()
    {
        var c = Create();
        var order = await c.Orders.CreateAsync(Dto(c));

        await c.Orders.OnStockReservationFailedAsync(order.Id, "còn 0");
        await c.Orders.OnStockReservationFailedAsync(order.Id, "còn 0");

        var mail = Assert.Single(c.Mails, m => m.Kind == OrderMailRequested.StatusChanged);
        Assert.Equal((order.Id, "Cancelled", OrderMailRequested.OutOfStock), (mail.OrderId, mail.OrderStatus, mail.CancelReason));
    }

    [Fact]
    public async Task CustomerCancel_MailsCustomer()
    {
        var c = Create();
        var order = await c.Orders.CreateAsync(Dto(c));
        await c.Orders.CancelByCustomerAsync(order.OrderCode, "u1", null);
        Assert.Equal(OrderMailRequested.CancelledByCustomer, Assert.Single(c.Mails, m => m.OrderStatus == "Cancelled").CancelReason);
    }

    [Theory]
    [InlineData("BANK", 1)]
    [InlineData("COD", 0)]   // trả tận tay, không cần thư
    public async Task StaffConfirmsPayment_MailsPrepaidCustomerOnly(string method, int mails)
    {
        var c = Create();
        var order = await c.Orders.CreateAsync(Dto(c, method));
        await c.Orders.ConfirmPaymentAsync(order.OrderCode, null, "Admin");
        Assert.Equal(mails, c.Mails.Count(m => m.Kind == OrderMailRequested.PaymentReceived));
    }

    // ───────────── Đơn trả trước quá hạn ─────────────

    private static async Task<Order> AgedAsync(Ctx c, string method, double hours)
    {
        var dto = await c.Orders.CreateAsync(Dto(c, method));
        var order = c.Db.Set<Order>().Single(o => o.Id == dto.Id);
        order.CreatedAt = DateTime.UtcNow.AddHours(-hours);
        c.Db.SaveChanges();
        return order;
    }

    private static void AddPayment(Ctx c, Order order, string status, double minutesAgo, string? code = null)
    {
        c.Db.Set<PaymentTransaction>().Add(new PaymentTransaction
        {
            OrderId = order.Id, Provider = "VNPAY", TxnRef = Guid.NewGuid().ToString("N"), Amount = 1, Status = status,
            ResponseCode = code, CreatedAt = DateTime.UtcNow.AddMinutes(-minutesAgo)
        });
        c.Db.SaveChanges();
    }

    [Theory]
    [InlineData("VNPAY", 25, true)]
    [InlineData("ZALOPAY", 25, true)]
    [InlineData("BANK", 25, true)]
    [InlineData("VNPAY", 23, false)]   // chưa quá hạn
    [InlineData("COD", 100, false)]    // trả khi nhận hàng
    public async Task ExpiredUnpaid_ByMethodAndAge(string method, double hours, bool expired)
    {
        var c = Create();
        var order = await AgedAsync(c, method, hours);

        Assert.Equal(expired ? [order.Id] : [], await c.Orders.FindExpiredUnpaidAsync());
        Assert.Equal(expired, await c.Orders.CancelExpiredUnpaidAsync(order.Id));
        Assert.Equal(expired ? "Cancelled" : "Pending", order.OrderStatus);
    }

    [Fact]
    public async Task ExpiredUnpaid_ReleasesStock_TellsCustomer()
    {
        var c = Create();
        var order = await AgedAsync(c, "VNPAY", 30);

        Assert.True(await c.Orders.CancelExpiredUnpaidAsync(order.Id));
        Assert.False(await c.Orders.CancelExpiredUnpaidAsync(order.Id));   // đã hủy thì thôi

        Assert.Equal(order.Id, Assert.Single(c.Events.Of<OrderCancelled>()).OrderId);
        Assert.Equal(OrderMailRequested.Unpaid, Assert.Single(c.Mails, m => m.OrderStatus == "Cancelled").CancelReason);
        Assert.Contains(order.Histories, h => h.Note!.Contains("Chưa thanh toán sau 24 giờ") && h.ChangedBy!.Contains("Hệ thống"));
    }

    [Theory]
    [InlineData("Pending", 10, null, false)]     // vừa mở cổng thanh toán, có thể đang trả
    [InlineData("Pending", 600, null, true)]     // mở từ lâu rồi bỏ
    [InlineData("Failed", 10, "24", true)]       // đã bấm hủy ở cổng
    [InlineData("Failed", 600, "SHORT", false)]  // đã chuyển khoản một phần → admin xử lý
    [InlineData("Succeeded", 600, "00", false)]
    public async Task ExpiredUnpaid_SkipsOrdersWithMoneyOrPaymentInProgress(string status, double minutesAgo, string? code, bool expired)
    {
        var c = Create();
        var order = await AgedAsync(c, "VNPAY", 30);
        AddPayment(c, order, status, minutesAgo, code);
        Assert.Equal(expired, (await c.Orders.FindExpiredUnpaidAsync()).Count == 1);
    }

    [Theory]
    [InlineData("Paid", "Pending")]
    [InlineData("Unpaid", "Confirmed")]   // shop đã nhận xử lý → không tự hủy
    public async Task ExpiredUnpaid_SkipsPaidOrHandledOrders(string payment, string status)
    {
        var c = Create();
        var order = await AgedAsync(c, "VNPAY", 30);
        (order.PaymentStatus, order.OrderStatus) = (payment, status);
        c.Db.SaveChanges();
        Assert.Empty(await c.Orders.FindExpiredUnpaidAsync());
    }

    [Fact]
    public async Task ExpiredUnpaid_CanBeTurnedOff_AndBankNeedsSePay()
    {
        var off = Create(expireHours: 0);
        var order = await AgedAsync(off, "VNPAY", 500);
        Assert.Empty(await off.Orders.FindExpiredUnpaidAsync());
        Assert.False(await off.Orders.CancelExpiredUnpaidAsync(order.Id));

        // Không nối SePay: tiền chuyển khoản do admin xác nhận tay, tự hủy có thể hủy nhầm đơn khách đã trả.
        var manual = Create(sePay: new SePayOptions());
        await AgedAsync(manual, "BANK", 500);
        Assert.Empty(await manual.Orders.FindExpiredUnpaidAsync());
    }

    [Fact]
    public async Task OrderDto_ShowsPaymentDeadline_OnlyWhilePaymentIsAwaited()
    {
        var c = Create();
        var prepaid = await c.Orders.CreateAsync(Dto(c, "VNPAY"));
        Assert.Equal(prepaid.CreatedAt.AddHours(24), prepaid.PayBefore);
        Assert.Null((await c.Orders.CreateAsync(Dto(c))).PayBefore);
        Assert.Null((await c.Orders.ConfirmPaymentAsync(prepaid.OrderCode, null, "Admin"))!.PayBefore);
    }
}
