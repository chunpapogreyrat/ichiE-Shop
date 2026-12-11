using System.Text.Json;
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
/// Ví ZaloPay (API v2, sandbox): ký/kiểm chữ ký, tạo đơn, trang quay về (kiểm checksum rồi hỏi lại ZaloPay), callback.
/// Gọi HTTP tới ZaloPay được thay bằng <see cref="FakeGateway"/>.
/// </summary>
public class ZaloPayServiceTests
{
    private const string AppId = "2554";
    private const string Key1 = "TESTKEY1-abcdefghijklmnopqrstuvwx";
    private const string Key2 = "TESTKEY2-abcdefghijklmnopqrstuvwx";

    private sealed class FakeGateway : IZaloPayGateway
    {
        public List<IReadOnlyDictionary<string, string>> Created { get; } = new();
        public List<IReadOnlyDictionary<string, string>> Queried { get; } = new();
        public ZaloPayCreateResponse CreateReply { get; set; } =
            new() { ReturnCode = 1, OrderUrl = "https://qcgateway.zalopay.vn/openinapp?order=abc" };
        public Func<string, ZaloPayQueryResponse> QueryReply { get; set; } = _ => new() { ReturnCode = 3 };
        public bool QueryFails { get; set; }

        public Task<ZaloPayCreateResponse> CreateOrderAsync(IReadOnlyDictionary<string, string> form, CancellationToken ct = default)
        {
            Created.Add(form);
            return Task.FromResult(CreateReply);
        }

        public Task<ZaloPayQueryResponse> QueryAsync(IReadOnlyDictionary<string, string> form, CancellationToken ct = default)
        {
            Queried.Add(form);
            if (QueryFails) throw new BusinessException("Chưa kết nối được tới ZaloPay, bạn thử lại sau ít phút nhé.");
            return Task.FromResult(QueryReply(form["app_trans_id"]));
        }
    }

    private sealed record Ctx(ZaloPayService Pay, OrderService Orders, TestDbContext Db, RecordingEvents Events, FakeGateway Gateway);

    private static Ctx Create(bool configured = true, string callbackUrl = "")
    {
        var (db, uow) = TestUnitOfWork.Create();
        var events = new RecordingEvents();
        var gateway = new FakeGateway();
        var options = new ZaloPayOptions
        {
            AppId = configured ? AppId : "", Key1 = configured ? Key1 : "", Key2 = configured ? Key2 : "",
            RedirectUrl = "http://localhost:5200/Checkout/ZaloPayReturn", CallbackUrl = callbackUrl
        };
        return new Ctx(
            new ZaloPayService(uow, events, gateway, Microsoft.Extensions.Options.Options.Create(options), NullLogger<ZaloPayService>.Instance),
            new OrderService(uow, new CouponService(uow), events), db, events, gateway);
    }

    private static async Task<OrderDto> PlaceAsync(Ctx c, string payment = "ZALOPAY", string? userId = "u1")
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

    /// <summary>Giả lập tham số ZaloPay gắn khi đưa khách quay về (checksum ký bằng key2).</summary>
    private static Dictionary<string, string?> Redirect(string appTransId, decimal amount, string status = "1", string key2 = Key2)
    {
        var q = new Dictionary<string, string?>
        {
            ["amount"] = ((long)amount).ToString(), ["appid"] = AppId, ["apptransid"] = appTransId, ["bankcode"] = "",
            ["discountamount"] = "0", ["pmcid"] = "38", ["status"] = status,
        };
        q["checksum"] = ZaloPaySigner.HmacSha256(key2,
            string.Join("|", q["appid"], q["apptransid"], q["pmcid"], q["bankcode"], q["amount"], q["discountamount"], q["status"]));
        return q;
    }

    private static ZaloPayCallbackDto Callback(string appTransId, decimal amount, string key2 = Key2)
    {
        var data = JsonSerializer.Serialize(new
        {
            app_id = 2554, app_trans_id = appTransId, app_time = 1765400000000L, app_user = "u1", amount = (long)amount,
            embed_data = "{}", item = "[]", zp_trans_id = 251211000012345L, server_time = 1765400100000L, channel = 38,
            merchant_user_id = "x", user_fee_amount = 0, discount_amount = 0
        });
        return new ZaloPayCallbackDto { Data = data, Mac = ZaloPaySigner.HmacSha256(key2, data), Type = 1 };
    }

    // ───────────── Ký / kiểm chữ ký ─────────────

    [Fact]
    public void Hmac_MatchesKnownSha256Vector()
    {
        Assert.Equal("f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8",
            ZaloPaySigner.HmacSha256("key", "The quick brown fox jumps over the lazy dog"));
    }

    [Fact]
    public void AppTransId_StartsWithVietnamDate_UniquePerCall_Max40()
    {
        // 18:30 UTC ngày 11/12 = 01:30 ngày 12/12 giờ Việt Nam → tiền tố 261212_
        var id = ZaloPaySigner.AppTransId("ICE261211381202144042354", new DateTime(2026, 12, 11, 18, 30, 5, 120, DateTimeKind.Utc));
        Assert.StartsWith("261212_", id);
        Assert.True(id.Length <= 40);
        Assert.EndsWith("01300512", id);

        var longCode = ZaloPaySigner.AppTransId(new string('A', 60) + "XYZ", DateTime.UtcNow);
        Assert.Equal(40, longCode.Length);
        Assert.Contains("XYZ", longCode);   // giữ phần cuối của mã đơn
    }

    [Fact]
    public void VerifyRedirect_AcceptsOwnChecksum_RejectsTamperedOrWrongKey()
    {
        var q = Redirect("261211_X", 500_000m);
        Assert.True(ZaloPaySigner.VerifyRedirect(q, Key2));

        var tampered = new Dictionary<string, string?>(q) { ["amount"] = "1000" };
        Assert.False(ZaloPaySigner.VerifyRedirect(tampered, Key2));
        Assert.False(ZaloPaySigner.VerifyRedirect(Redirect("261211_X", 500_000m, key2: "other"), Key2));
        Assert.False(ZaloPaySigner.VerifyRedirect(new Dictionary<string, string?>(), Key2));
    }

    // ───────────── Tạo đơn ZaloPay ─────────────

    [Fact]
    public async Task CreatePaymentUrl_SavesPendingTransaction_AndSendsSignedForm()
    {
        var c = Create();
        var order = await PlaceAsync(c);

        var pay = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner);

        Assert.NotNull(pay);
        Assert.Equal("https://qcgateway.zalopay.vn/openinapp?order=abc", pay!.PaymentUrl);
        var form = Assert.Single(c.Gateway.Created);
        Assert.Equal(AppId, form["app_id"]);
        Assert.Equal(((long)order.GrandTotal).ToString(), form["amount"]);
        Assert.Equal(pay.AppTransId, form["app_trans_id"]);
        Assert.Equal("u1", form["app_user"]);
        Assert.Contains("http://localhost:5200/Checkout/ZaloPayReturn", form["embed_data"]);
        Assert.False(form.ContainsKey("callback_url"));   // chưa có địa chỉ công khai → không gửi
        Assert.Equal(
            ZaloPaySigner.OrderMac(Key1, AppId, form["app_trans_id"], form["app_user"], long.Parse(form["amount"]),
                long.Parse(form["app_time"]), form["embed_data"], form["item"]),
            form["mac"]);

        var txn = await c.Db.Set<PaymentTransaction>().SingleAsync();
        Assert.Equal(ZaloPayService.Provider, txn.Provider);
        Assert.Equal(PaymentTransaction.StatusPending, txn.Status);
        Assert.Equal(pay.AppTransId, txn.TxnRef);
    }

    [Fact]
    public async Task CreatePaymentUrl_SendsCallbackUrl_WhenConfigured()
    {
        var c = Create(callbackUrl: "https://shop.example.com/Checkout/ZaloPayCallback");
        var order = await PlaceAsync(c);
        await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner);
        Assert.Equal("https://shop.example.com/Checkout/ZaloPayCallback", Assert.Single(c.Gateway.Created)["callback_url"]);
    }

    [Fact]
    public async Task CreatePaymentUrl_RejectsOtherMethods_CancelledPaidMissingConfig_AndStrangers()
    {
        var c = Create();
        var vnpay = await PlaceAsync(c, "VNPAY");
        await Assert.ThrowsAsync<BusinessException>(() => c.Pay.CreatePaymentUrlAsync(vnpay.OrderCode, Owner));

        var cancelled = await PlaceAsync(c);
        await c.Orders.UpdateStatusAsync(cancelled.OrderCode, "Cancelled", null, "A");
        await Assert.ThrowsAsync<BusinessException>(() => c.Pay.CreatePaymentUrlAsync(cancelled.OrderCode, Owner));

        var paid = await PlaceAsync(c);
        await c.Orders.ConfirmPaymentAsync(paid.OrderCode, null, "A");
        await Assert.ThrowsAsync<BusinessException>(() => c.Pay.CreatePaymentUrlAsync(paid.OrderCode, Owner));

        var mine = await PlaceAsync(c);
        Assert.Null(await c.Pay.CreatePaymentUrlAsync(mine.OrderCode, new OrderViewer("someone-else", false)));

        var noConfig = Create(configured: false);
        var o = await PlaceAsync(noConfig);
        await Assert.ThrowsAsync<BusinessException>(() => noConfig.Pay.CreatePaymentUrlAsync(o.OrderCode, Owner));
        Assert.Empty(c.Gateway.Created);
    }

    [Fact]
    public async Task CreatePaymentUrl_ZaloPayRejects_MarksFailed_AndExplains()
    {
        var c = Create();
        c.Gateway.CreateReply = new ZaloPayCreateResponse { ReturnCode = 2, SubReturnCode = -402, SubReturnMessage = "Chữ ký không hợp lệ" };
        var order = await PlaceAsync(c);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner));
        Assert.Contains("Chữ ký không hợp lệ", ex.Message);
        Assert.Equal(PaymentTransaction.StatusFailed, (await c.Db.Set<PaymentTransaction>().SingleAsync()).Status);
    }

    // ───────────── Trang quay về ─────────────

    [Fact]
    public async Task Return_ConfirmedByQuery_MarksPaidOnce_AndQueuesMail()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = (await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner))!;
        c.Gateway.QueryReply = _ => new ZaloPayQueryResponse { ReturnCode = 1, Amount = (long)pay.Amount, ZpTransId = 251211000099 };

        var r = await c.Pay.HandleReturnAsync(Redirect(pay.AppTransId, pay.Amount));

        Assert.True(r.Valid);
        Assert.True(r.Success);
        Assert.Equal("Paid", r.PaymentStatus);
        Assert.Equal("251211000099", r.TransactionNo);
        var query = Assert.Single(c.Gateway.Queried);
        Assert.Equal(ZaloPaySigner.QueryMac(Key1, AppId, pay.AppTransId), query["mac"]);

        // Tải lại trang quay về: không hỏi lại, không ghi lịch sử / gửi thư lần hai.
        var again = await c.Pay.HandleReturnAsync(Redirect(pay.AppTransId, pay.Amount));
        Assert.True(again.Success);
        Assert.Single(c.Gateway.Queried);

        var saved = await c.Db.Set<Order>().Include(o => o.Histories).SingleAsync(o => o.OrderCode == order.OrderCode);
        Assert.Equal("Paid", saved.PaymentStatus);
        var h = Assert.Single(saved.Histories, x => x.Status == "Đã xác nhận thanh toán");
        Assert.Equal(ZaloPayService.GatewayActor, h.ChangedBy);
        Assert.Contains("ZaloPay", h.Note);
        Assert.Single(c.Events.Of<OrderMailRequested>(), m => m.Kind == OrderMailRequested.PaymentReceived && m.OrderId == order.Id);
    }

    [Fact]
    public async Task Return_InvalidChecksumOrUnknown_ChangesNothing()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = (await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner))!;

        Assert.False((await c.Pay.HandleReturnAsync(Redirect(pay.AppTransId, pay.Amount, key2: "sai"))).Valid);
        Assert.False((await c.Pay.HandleReturnAsync(Redirect("261211_KHONGCO", pay.Amount))).Valid);
        Assert.Empty(c.Gateway.Queried);
        Assert.Equal("Unpaid", (await c.Db.Set<Order>().SingleAsync(o => o.OrderCode == order.OrderCode)).PaymentStatus);
    }

    [Fact]
    public async Task Return_UrlSaysPaid_ButQuerySaysFailedOrWrongAmount_NotPaid()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = (await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner))!;

        // ZaloPay báo đúng là đã trả nhưng sai số tiền → không ghi nhận
        c.Gateway.QueryReply = _ => new ZaloPayQueryResponse { ReturnCode = 1, Amount = 1000 };
        var wrong = await c.Pay.HandleReturnAsync(Redirect(pay.AppTransId, pay.Amount));
        Assert.False(wrong.Success);
        Assert.Equal("Unpaid", wrong.PaymentStatus);

        // ZaloPay báo thất bại → giao dịch Failed, lịch sử ghi lý do
        c.Gateway.QueryReply = _ => new ZaloPayQueryResponse { ReturnCode = 2, SubReturnMessage = "Số dư không đủ" };
        var failed = await c.Pay.HandleReturnAsync(Redirect(pay.AppTransId, pay.Amount));
        Assert.False(failed.Success);
        Assert.Equal("Số dư không đủ", failed.Reason);

        var saved = await c.Db.Set<Order>().Include(o => o.Histories).SingleAsync(o => o.OrderCode == order.OrderCode);
        Assert.Equal("Unpaid", saved.PaymentStatus);
        Assert.Contains(saved.Histories, x => x.Status == "Thanh toán ZaloPay không thành công" && x.Note == "Số dư không đủ");
        Assert.Equal(PaymentTransaction.StatusFailed, (await c.Db.Set<PaymentTransaction>().SingleAsync()).Status);
    }

    [Fact]
    public async Task Return_NotPaidYet_OrQueryDown_KeepsPending()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = (await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner))!;

        // Khách đóng trang ZaloPay (status khác 1) và ZaloPay báo chưa thanh toán → chưa hoàn tất, không phải "đang xử lý"
        var closed = await c.Pay.HandleReturnAsync(Redirect(pay.AppTransId, pay.Amount, status: "-49"));
        Assert.True(closed.Valid);
        Assert.False(closed.Success);
        Assert.False(closed.Processing);
        Assert.Contains("chưa hoàn tất", closed.Reason);

        // ZaloPay không trả lời → đang xử lý, khách tải lại sau
        c.Gateway.QueryFails = true;
        var down = await c.Pay.HandleReturnAsync(Redirect(pay.AppTransId, pay.Amount));
        Assert.True(down.Processing);

        Assert.Equal(PaymentTransaction.StatusPending, (await c.Db.Set<PaymentTransaction>().SingleAsync()).Status);
        Assert.Equal("Unpaid", (await c.Db.Set<Order>().SingleAsync(o => o.OrderCode == order.OrderCode)).PaymentStatus);
    }

    // ───────────── Callback ─────────────

    [Fact]
    public async Task Callback_ValidMac_MarksPaid_SecondCallIsDuplicate()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = (await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner))!;

        Assert.Equal(-1, (await c.Pay.HandleCallbackAsync(Callback(pay.AppTransId, pay.Amount, key2: "sai"))).ReturnCode);
        Assert.Equal(0, (await c.Pay.HandleCallbackAsync(Callback(pay.AppTransId, 1000))).ReturnCode);   // sai số tiền

        Assert.Equal(1, (await c.Pay.HandleCallbackAsync(Callback(pay.AppTransId, pay.Amount))).ReturnCode);
        Assert.Equal(2, (await c.Pay.HandleCallbackAsync(Callback(pay.AppTransId, pay.Amount))).ReturnCode);

        var saved = await c.Db.Set<Order>().Include(o => o.Histories).SingleAsync(o => o.OrderCode == order.OrderCode);
        Assert.Equal("Paid", saved.PaymentStatus);
        Assert.Single(saved.Histories, x => x.Status == "Đã xác nhận thanh toán");
        Assert.Equal("251211000012345", (await c.Db.Set<PaymentTransaction>().SingleAsync()).ProviderTransactionNo);

        // Khách quay về sau callback: thấy đã thanh toán, không hỏi ZaloPay nữa
        var r = await c.Pay.HandleReturnAsync(Redirect(pay.AppTransId, pay.Amount));
        Assert.True(r.Success);
        Assert.Empty(c.Gateway.Queried);
    }

    [Fact]
    public void PaymentMethods_AcceptZaloPay_KeepMoMoLabelForOldOrders()
    {
        Assert.Equal("ZALOPAY", PaymentMethods.Normalize("zalopay"));
        Assert.Equal("Ví ZaloPay", PaymentMethods.Label("ZALOPAY"));
        Assert.Equal("Ví điện tử MoMo", PaymentMethods.Label("MOMO"));
    }
}
