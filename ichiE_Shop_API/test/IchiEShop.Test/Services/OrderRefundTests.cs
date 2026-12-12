using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Test.Services;

/// <summary>Đơn đã trả tiền mà bị hủy: nhắc hoàn tiền và ghi nhận đã hoàn (ban-giao §4.53).</summary>
public class OrderRefundTests
{
    private readonly TestDbContext _ctx;
    private readonly IUnitOfWork _uow;
    private readonly RecordingEvents _events = new();
    private readonly OrderService _svc;

    public OrderRefundTests()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        _ctx = ctx;
        _uow = uow;
        _svc = new OrderService(uow, new CouponService(uow), _events);
    }

    private async Task<string> PlaceAsync(bool paid, bool cancelled)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(), Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = 100_000m, StockQuantity = 10, RowVersion = new byte[8]
        };
        _ctx.Set<CatalogProduct>().Add(p);
        await _ctx.SaveChangesAsync();
        var code = (await _svc.CreateAsync(new CreateOrderDto
        {
            UserId = "u1", RecipientName = "Test", RecipientPhone = "0900000000", ShippingAddress = "Addr", PaymentMethod = "BANK",
            Items = [new() { ProductId = p.Id, Quantity = 1 }]
        })).OrderCode;
        if (paid) await _svc.ConfirmPaymentAsync(code, null, "A");
        if (cancelled) await _svc.UpdateStatusAsync(code, "Cancelled", null, "A");
        return code;
    }

    private async Task<string> ErrorAsync(string code, string? note = "FT123") =>
        (await Assert.ThrowsAsync<BusinessException>(() => _svc.MarkRefundedAsync(code, note, "A"))).Message;

    [Fact]
    public async Task PaidThenCancelled_NeedsRefund_ThenMarkedOnce_WithActorAndMail()
    {
        var code = await PlaceAsync(paid: true, cancelled: true);
        var order = await _ctx.Set<Order>().AsNoTracking().SingleAsync(o => o.OrderCode == code);
        Assert.True(PaymentStatuses.NeedsRefund(order.OrderStatus, order.PaymentStatus));

        var done = await _svc.MarkRefundedAsync(code, "  Chuyển khoản FT123 ", "Nhân viên A (Staff)");

        Assert.Equal(PaymentStatuses.Refunded, done!.PaymentStatus);
        Assert.Equal("Cancelled", done.OrderStatus);
        var h = done.Histories.Last();
        Assert.Equal(("Đã hoàn tiền", "Chuyển khoản FT123", "Nhân viên A (Staff)"), (h.Status, h.Note, h.ChangedBy));
        Assert.Single(_events.Of<OrderMailRequested>(), m => m.Kind == OrderMailRequested.Refunded);

        Assert.Contains("trước đó", await ErrorAsync(code));   // bấm hai lần không ghi hai lần
        Assert.Single(_events.Of<OrderMailRequested>(), m => m.Kind == OrderMailRequested.Refunded);
    }

    [Fact]
    public async Task Refund_Rejected_WhenNothingToRefund_OrNoteMissing()
    {
        Assert.Contains("đã hủy", await ErrorAsync(await PlaceAsync(paid: true, cancelled: false)));
        Assert.Contains("chưa nhận tiền", await ErrorAsync(await PlaceAsync(paid: false, cancelled: true)));
        Assert.Contains("mã giao dịch", await ErrorAsync(await PlaceAsync(paid: true, cancelled: true), "  "));
        Assert.Null(await _svc.MarkRefundedAsync("ICHIE-000000", "FT", "A"));
    }

    [Fact]
    public async Task CustomerCancelsPaidOrder_AlsoNeedsRefund()
    {
        var code = await PlaceAsync(paid: true, cancelled: false);
        var dto = await _svc.CancelByCustomerAsync(code, "u1", null);
        Assert.Equal("Cần hoàn tiền", PaymentStatuses.Label(dto!.OrderStatus, dto.PaymentStatus));
        Assert.Equal("Đang chờ hoàn tiền", PaymentStatuses.CustomerLabel(dto.OrderStatus, dto.PaymentStatus));
    }

    [Fact]
    public async Task ListFilters_AndBell_CountOnlyOrdersStillOwingRefund()
    {
        var owing = await PlaceAsync(paid: true, cancelled: true);
        var refunded = await PlaceAsync(paid: true, cancelled: true);
        await _svc.MarkRefundedAsync(refunded, "FT", "A");
        await PlaceAsync(paid: false, cancelled: true);
        await PlaceAsync(paid: true, cancelled: false);

        async Task<string[]> Codes(string status) =>
            (await _svc.GetPagedAsync(new OrderQueryParams { Status = status })).Items.Select(o => o.OrderCode).ToArray();
        Assert.Equal([owing], await Codes(PaymentStatuses.NeedsRefundFilter));
        Assert.Equal([refunded], await Codes(PaymentStatuses.Refunded));
        Assert.Equal(3, (await Codes("Cancelled")).Length);

        Assert.Equal(1, (await new DashboardService(_uow, new RevenueService(_uow), _svc).GetNotificationsAsync()).RefundsDue);
    }

    [Fact]
    public void Mail_CancelledPaidOrder_StatesAmountOwed_RefundedMailConfirmsIt()
    {
        var order = new Order
        {
            OrderCode = "ICE1", RecipientName = "Khách", RecipientPhone = "0900000000", RecipientEmail = "k@ichie.test",
            ShippingAddress = "A", PaymentMethod = "BANK", PaymentStatus = "Paid", OrderStatus = "Cancelled", GrandTotal = 1_450_000m
        };
        string Html(string kind, string? status = null) => System.Net.WebUtility.HtmlDecode(
            OrderMailService.Render(new IchiEShop.Mail.MailOptions(), order, kind, status)!.Value.Html);

        var cancelled = Html(OrderMailRequested.StatusChanged, "Cancelled");
        Assert.Contains("shop sẽ hoàn lại 1.450.000đ", cancelled);
        Assert.Contains("Chờ hoàn tiền", cancelled);

        order.PaymentStatus = "Refunded";
        var refunded = Html(OrderMailRequested.Refunded);
        Assert.Contains("đã hoàn 1.450.000đ", refunded);
        Assert.DoesNotContain("Chờ thanh toán", refunded);

        order.PaymentStatus = "Unpaid";
        Assert.DoesNotContain("hoàn lại", Html(OrderMailRequested.StatusChanged, "Cancelled"));
    }
}
