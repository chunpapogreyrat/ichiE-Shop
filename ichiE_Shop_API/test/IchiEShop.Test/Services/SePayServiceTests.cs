using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace IchiEShop.Test.Services;

/// <summary>
/// Chuyển khoản tự xác nhận qua SePay: nhận diện mã đơn trong nội dung, đối chiếu số tiền, chống ghi trùng, mã VietQR,
/// hỏi theo đơn và quét nền. Gọi HTTP tới SePay được thay bằng <see cref="FakeGateway"/>.
/// </summary>
public class SePayServiceTests
{
    private const string Account = "0000000001";

    private sealed class FakeGateway : ISePayGateway
    {
        public List<SePayTransaction> Transactions { get; } = new();
        public int Calls { get; private set; }
        public bool Fails { get; set; }

        public Task<IReadOnlyList<SePayTransaction>> ListIncomingAsync(string? search, DateTime fromUtc, CancellationToken ct = default)
        {
            Calls++;
            if (Fails) throw new BusinessException("Chưa kết nối được SePay, thử lại sau ít phút.");
            IReadOnlyList<SePayTransaction> list = Transactions
                .Where(t => search is null || (t.Content ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            return Task.FromResult(list);
        }
    }

    private sealed record Ctx(SePayService Pay, OrderService Orders, TestDbContext Db, RecordingEvents Events, FakeGateway Gateway);

    private static Ctx Create(bool configured = true)
    {
        var (db, uow) = TestUnitOfWork.Create();
        var events = new RecordingEvents();
        var gateway = new FakeGateway();
        var options = new SePayOptions
        {
            ApiToken = configured ? "TEST-TOKEN" : "", Bank = "MBBank", BankDisplayName = "MB Bank",
            AccountNumber = Account, AccountName = "ICHIE SHOP"
        };
        return new Ctx(
            new SePayService(uow, events, gateway, Microsoft.Extensions.Options.Options.Create(options), NullLogger<SePayService>.Instance),
            new OrderService(uow, new CouponService(uow), events), db, events, gateway);
    }

    private static async Task<OrderDto> PlaceAsync(Ctx c, string payment = "BANK", string? userId = "u1")
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(), Name = "P-" + uid, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1,
            Price = 250_000m, StockQuantity = 10, RowVersion = new byte[8]
        };
        c.Db.Set<CatalogProduct>().Add(p);
        await c.Db.SaveChangesAsync();
        return await c.Orders.CreateAsync(new CreateOrderDto
        {
            UserId = userId, RecipientName = "Test", RecipientPhone = "0900000000", ShippingAddress = "Addr",
            PaymentMethod = payment,
            Items = new List<CreateOrderItemDto> { new() { ProductId = p.Id, Quantity = 2 } }
        });
    }

    private static readonly OrderViewer Owner = new("u1", false);

    private static SePayTransaction Tx(string content, decimal amount, string? reference = null, string account = Account, string type = "in") => new()
    {
        Id = Guid.NewGuid().ToString(), TransactionDate = "2026-12-11 22:55:00", AccountNumber = account, TransferType = type,
        AmountIn = (long)amount, Content = content, ReferenceNumber = reference ?? "SB" + Guid.NewGuid().ToString("N")[..10],
        BankBrandName = "MBBank"
    };

    private static Task<Order> OrderAsync(Ctx c, string code) =>
        c.Db.Set<Order>().Include(o => o.Histories).SingleAsync(o => o.OrderCode == code);

    // ───────────── Nhận diện mã đơn / mã QR ─────────────

    [Fact]
    public void OrderCodes_FoundAnywhereInContent_CaseInsensitive()
    {
        Assert.Equal(new[] { "ICE261211123456" }, SePayMatcher.OrderCodes("IBFT ice261211123456 thanh toan"));
        Assert.Equal(new[] { "ICE261211123456", "ICE261211654321" },
            SePayMatcher.OrderCodes("ICE261211123456 ICE261211654321 ICE261211123456"));
        Assert.Empty(SePayMatcher.OrderCodes("chuyen tien an trua"));
        Assert.Empty(SePayMatcher.OrderCodes("ICE2612"));   // thiếu số → không phải mã đơn
        Assert.Empty(SePayMatcher.OrderCodes(null));
    }

    [Fact]
    public void QrUrl_HasAccountBankAmountAndOrderCode()
    {
        var url = SePayMatcher.QrUrl(new SePayOptions { Bank = "MBBank", AccountNumber = Account }, 1_999_000.4m, "ICE261211123456");
        Assert.Equal("https://qr.sepay.vn/img?acc=0000000001&bank=MBBank&amount=1999000&des=ICE261211123456&template=compact", url);
    }

    // ───────────── Ghi nhận giao dịch ─────────────

    [Fact]
    public async Task Apply_EnoughMoney_MarksPaidOnce_QueuesMail()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var tx = Tx($"IBFT {order.OrderCode} thanh toan", order.GrandTotal, reference: "SB0001");

        Assert.True(await c.Pay.ApplyAsync(tx));
        Assert.False(await c.Pay.ApplyAsync(tx));   // cùng mã tham chiếu → bỏ qua
        Assert.False(await c.Pay.ApplyAsync(Tx(order.OrderCode, order.GrandTotal, reference: "SB0001")));

        var saved = await OrderAsync(c, order.OrderCode);
        Assert.Equal("Paid", saved.PaymentStatus);
        var h = Assert.Single(saved.Histories, x => x.Status == "Đã xác nhận thanh toán");
        Assert.Equal(SePayService.GatewayActor, h.ChangedBy);
        Assert.Contains("SB0001", h.Note);
        var txn = await c.Db.Set<PaymentTransaction>().SingleAsync();
        Assert.Equal(SePayService.Provider, txn.Provider);
        Assert.Equal(PaymentTransaction.StatusSucceeded, txn.Status);
        Assert.Single(c.Events.Of<OrderMailRequested>(), m => m.Kind == OrderMailRequested.PaymentReceived && m.OrderId == order.Id);
    }

    [Fact]
    public async Task Apply_ShortMoney_StaysUnpaid_InfoShowsNotice_ThenTopUpDoesNotDoubleCount()
    {
        var c = Create();
        var order = await PlaceAsync(c);

        Assert.False(await c.Pay.ApplyAsync(Tx(order.OrderCode, 100_000m)));
        var saved = await OrderAsync(c, order.OrderCode);
        Assert.Equal("Unpaid", saved.PaymentStatus);
        Assert.Contains(saved.Histories, x => x.Status == "Nhận chuyển khoản chưa đủ" && x.Note!.Contains("thiếu"));
        var info = await c.Pay.GetInfoAsync(order.OrderCode, Owner);
        Assert.Contains("100.000đ", info!.Notice);
        Assert.Equal(PaymentTransaction.StatusFailed, (await c.Db.Set<PaymentTransaction>().SingleAsync()).Status);
        Assert.DoesNotContain(c.Events.Of<OrderMailRequested>(), m => m.Kind == OrderMailRequested.PaymentReceived);
    }

    [Fact]
    public async Task Apply_Overpaid_PaidWithNote_CancelledOrder_NoMailNeedsRefund()
    {
        var c = Create();
        var over = await PlaceAsync(c);
        Assert.True(await c.Pay.ApplyAsync(Tx(over.OrderCode, over.GrandTotal + 5_000m)));
        Assert.Contains((await OrderAsync(c, over.OrderCode)).Histories, x => x.Note!.Contains("chuyển dư 5.000đ"));

        var cancelled = await PlaceAsync(c);
        await c.Orders.UpdateStatusAsync(cancelled.OrderCode, "Cancelled", null, "A");
        await c.Pay.ApplyAsync(Tx(cancelled.OrderCode, cancelled.GrandTotal));
        var saved = await OrderAsync(c, cancelled.OrderCode);
        Assert.Contains(saved.Histories, x => x.Note != null && x.Note.Contains("cần hoàn tiền"));
        Assert.DoesNotContain(c.Events.Of<OrderMailRequested>(), m => m.OrderId == saved.Id && m.Kind == OrderMailRequested.PaymentReceived);
    }

    [Fact]
    public async Task Apply_IgnoresOtherAccount_MoneyOut_NoCode_NonBankOrder_AndWhenNotConfigured()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var cod = await PlaceAsync(c, "COD");

        Assert.False(await c.Pay.ApplyAsync(Tx(order.OrderCode, order.GrandTotal, account: "9999999999")));
        Assert.False(await c.Pay.ApplyAsync(Tx(order.OrderCode, order.GrandTotal, type: "out")));
        Assert.False(await c.Pay.ApplyAsync(Tx("chuyen tien", order.GrandTotal)));
        Assert.False(await c.Pay.ApplyAsync(Tx(cod.OrderCode, cod.GrandTotal)));

        var off = Create(configured: false);
        var o2 = await PlaceAsync(off);
        Assert.False(await off.Pay.ApplyAsync(Tx(o2.OrderCode, o2.GrandTotal)));

        Assert.Equal("Unpaid", (await OrderAsync(c, order.OrderCode)).PaymentStatus);
        Assert.Empty(await c.Db.Set<PaymentTransaction>().ToListAsync());
    }

    // ───────────── Thông tin chuyển khoản / hỏi theo đơn / quét nền ─────────────

    [Fact]
    public async Task GetInfo_OnlyOwnerAndBankOrders_HidesAccountWhenNotConfigured()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var info = await c.Pay.GetInfoAsync(order.OrderCode, Owner);
        Assert.NotNull(info);
        Assert.True(info!.Configured);
        Assert.Equal(order.OrderCode, info.Content);
        Assert.Equal(Account, info.AccountNumber);
        Assert.Equal("MB Bank", info.BankName);
        Assert.Contains($"des={order.OrderCode}", info.QrUrl);

        Assert.Null(await c.Pay.GetInfoAsync(order.OrderCode, new OrderViewer("someone-else", false)));
        Assert.NotNull(await c.Pay.GetInfoAsync(order.OrderCode, new OrderViewer(null, false, "0900000000")));   // khách vãng lai đúng SĐT
        Assert.Null(await c.Pay.GetInfoAsync((await PlaceAsync(c, "COD")).OrderCode, Owner));

        var off = Create(configured: false);
        var o2 = await PlaceAsync(off);
        var offInfo = await off.Pay.GetInfoAsync(o2.OrderCode, Owner);
        Assert.False(offInfo!.Configured);
        Assert.Null(offInfo.QrUrl);
        Assert.Null(offInfo.AccountNumber);
    }

    [Fact]
    public async Task Check_FindsTransferForThisOrder_ThrottlesRepeatCalls_SurvivesGatewayError()
    {
        var c = Create();
        var order = await PlaceAsync(c);

        var before = await c.Pay.CheckAsync(order.OrderCode, Owner);
        Assert.False(before!.Paid);
        Assert.Equal(1, c.Gateway.Calls);

        c.Gateway.Transactions.Add(Tx($"{order.OrderCode} chuyen khoan", order.GrandTotal));
        var throttled = await c.Pay.CheckAsync(order.OrderCode, Owner);   // ngay sau lần trước → không gọi SePay
        Assert.False(throttled!.Paid);
        Assert.Equal(1, c.Gateway.Calls);

        var other = await PlaceAsync(c);
        c.Gateway.Fails = true;
        Assert.False((await c.Pay.CheckAsync(other.OrderCode, Owner))!.Paid);   // SePay lỗi → vẫn trả thông tin, không ném lỗi

        c.Gateway.Fails = false;
        var third = await PlaceAsync(c);
        c.Gateway.Transactions.Add(Tx(third.OrderCode, third.GrandTotal));
        Assert.True((await c.Pay.CheckAsync(third.OrderCode, Owner))!.Paid);
    }

    [Fact]
    public async Task PollRecent_ConfirmsMatchingOrders_CountsOnlyNewlyPaid()
    {
        var c = Create();
        var a = await PlaceAsync(c);
        var b = await PlaceAsync(c);
        c.Gateway.Transactions.Add(Tx(a.OrderCode, a.GrandTotal));
        c.Gateway.Transactions.Add(Tx("tien dien thang 12", 300_000m));
        c.Gateway.Transactions.Add(Tx(b.OrderCode, 1_000m));

        Assert.Equal(1, await c.Pay.PollRecentAsync());
        Assert.Equal(0, await c.Pay.PollRecentAsync());   // chạy lại: không ghi trùng
        Assert.Equal("Paid", (await OrderAsync(c, a.OrderCode)).PaymentStatus);
        Assert.Equal("Unpaid", (await OrderAsync(c, b.OrderCode)).PaymentStatus);
        Assert.Equal(0, await Create(configured: false).Pay.PollRecentAsync());
    }

    [Fact]
    public void ParseVnTime_ConvertsToUtc()
    {
        Assert.Equal(new DateTime(2026, 12, 11, 15, 55, 0, DateTimeKind.Utc), SePayService.ParseVnTime("2026-12-11 22:55:00"));
        Assert.Null(SePayService.ParseVnTime("abc"));
    }
}
