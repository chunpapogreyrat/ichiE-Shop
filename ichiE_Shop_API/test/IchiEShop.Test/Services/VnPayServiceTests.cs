using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IchiEShop.Test.Services;

/// <summary>
/// Cổng VNPay (sandbox, chuẩn 2.1.0): ký/kiểm chữ ký, tạo đường dẫn thanh toán, xử lý kết quả cổng báo về
/// (IPN và trang quay về dùng chung một hàm).
/// </summary>
public class VnPayServiceTests
{
    private const string Secret = "TESTSECRETKEY0123456789ABCDEFGHI";
    private const string Tmn = "ICHIE001";

    private static VnPayOptions Options(bool configured = true) => new()
    {
        TmnCode = configured ? Tmn : "", HashSecret = configured ? Secret : "",
        ReturnUrl = "http://localhost:5200/Checkout/VnPayReturn"
    };

    private sealed record Ctx(VnPayService Pay, OrderService Orders, TestDbContext Db, RecordingEvents Events);

    private static Ctx Create(bool configured = true)
    {
        var (db, uow) = TestUnitOfWork.Create();
        var events = new RecordingEvents();
        return new Ctx(
            new VnPayService(uow, events, Microsoft.Extensions.Options.Options.Create(Options(configured)), NullLogger<VnPayService>.Instance),
            new OrderService(uow, new CouponService(uow), events), db, events);
    }

    private static async Task<OrderDto> PlaceAsync(Ctx c, string payment = "VNPAY", string? userId = "u1")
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

    /// <summary>Giả lập bộ tham số VNPay gửi về (đã ký bằng cùng chuỗi bí mật).</summary>
    private static Dictionary<string, string?> Callback(string txnRef, decimal amount, string response = "00",
        string status = "00", string secret = Secret, string tmn = Tmn)
    {
        var q = new Dictionary<string, string?>
        {
            ["vnp_Amount"] = ((long)amount * 100).ToString(),
            ["vnp_BankCode"] = "NCB",
            ["vnp_BankTranNo"] = "VNP14226112",
            ["vnp_CardType"] = "ATM",
            ["vnp_OrderInfo"] = "Thanh toan don hang " + txnRef,
            ["vnp_PayDate"] = "20261207143015",
            ["vnp_ResponseCode"] = response,
            ["vnp_TmnCode"] = tmn,
            ["vnp_TransactionNo"] = "14226112",
            ["vnp_TransactionStatus"] = status,
            ["vnp_TxnRef"] = txnRef,
        };
        q["vnp_SecureHash"] = VnPaySigner.HmacSha512(secret, VnPaySigner.BuildData(q));
        return q;
    }

    private static Dictionary<string, string?> QueryOf(string url) =>
        QueryHelpers.ParseQuery(new Uri(url).Query).ToDictionary(k => k.Key, k => (string?)k.Value.ToString());

    // ───────────── Ký / kiểm chữ ký ─────────────

    [Fact]
    public void Hmac_MatchesKnownSha512Vector()
    {
        // Bộ thử chuẩn của HMAC-SHA512 (khóa "key")
        Assert.Equal(
            "b42af09057bac1e2d41708e48a902e09b5ff7f12ab428a4fe86653c73dd248fb82f948a549f7b791a5b41915ee4d1ec3935357e4e2317250d0372afa2ebeeb3a",
            VnPaySigner.HmacSha512("key", "The quick brown fox jumps over the lazy dog"));
    }

    [Fact]
    public void BuildData_SortsByKey_EncodesLikeVnPay_SkipsHashAndEmpty()
    {
        var data = VnPaySigner.BuildData(new Dictionary<string, string?>
        {
            ["vnp_ReturnUrl"] = "http://localhost:5200/Checkout/VnPayReturn",
            ["vnp_OrderInfo"] = "Thanh toan don hang ICE1",
            ["vnp_Amount"] = "50000000",
            ["vnp_BankCode"] = "",
            ["vnp_SecureHash"] = "abc",
            ["vnp_SecureHashType"] = "HmacSHA512",
            ["khac"] = "x",
        });

        Assert.Equal("vnp_Amount=50000000&vnp_OrderInfo=Thanh+toan+don+hang+ICE1"
                     + "&vnp_ReturnUrl=http%3A%2F%2Flocalhost%3A5200%2FCheckout%2FVnPayReturn", data);
    }

    [Fact]
    public void CreateUrl_VerifiesAfterRoundTrip_AndTamperingBreaksSignature()
    {
        var url = VnPaySigner.CreateUrl("https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html", new Dictionary<string, string?>
        {
            ["vnp_Amount"] = "50000000", ["vnp_TxnRef"] = "ICE1", ["vnp_OrderInfo"] = "Thanh toan don hang ICE1"
        }, Secret);
        var q = QueryOf(url);

        Assert.True(VnPaySigner.Verify(q, Secret));
        Assert.False(VnPaySigner.Verify(q, "khoa-khac"));
        q["vnp_Amount"] = "100";
        Assert.False(VnPaySigner.Verify(q, Secret));
    }

    [Theory]
    [InlineData("20261207143015", 2026, 12, 7, 7, 30, 15)]   // 14:30 giờ VN = 07:30 UTC
    public void VnTime_RoundTripsThroughVietnamTime(string vn, int y, int mo, int d, int h, int mi, int s)
    {
        var utc = new DateTime(y, mo, d, h, mi, s, DateTimeKind.Utc);
        Assert.Equal(vn, VnPaySigner.VnTime(utc));
        Assert.Equal(utc, VnPaySigner.ParseVnTime(vn));
        Assert.Null(VnPaySigner.ParseVnTime("abc"));
    }

    // ───────────── Tạo đường dẫn thanh toán ─────────────

    [Fact]
    public async Task CreatePaymentUrl_SavesPendingTransaction_AndSignsTotalTimes100()
    {
        var c = Create();
        var order = await PlaceAsync(c);

        var pay = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, "::ffff:203.0.113.9");

        Assert.NotNull(pay);
        var q = QueryOf(pay!.PaymentUrl);
        Assert.StartsWith("https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html?", pay.PaymentUrl);
        Assert.True(VnPaySigner.Verify(q, Secret));
        Assert.Equal(((long)order.GrandTotal * 100).ToString(), q["vnp_Amount"]);
        Assert.Equal(Tmn, q["vnp_TmnCode"]);
        Assert.Equal("203.0.113.9", q["vnp_IpAddr"]);              // IPv4 bọc trong IPv6 được bóc ra
        Assert.Equal("http://localhost:5200/Checkout/VnPayReturn", q["vnp_ReturnUrl"]);
        Assert.StartsWith(order.OrderCode, pay.TxnRef);

        var txn = await c.Db.Set<PaymentTransaction>().SingleAsync();
        Assert.Equal(PaymentTransaction.StatusPending, txn.Status);
        Assert.Equal(pay.TxnRef, txn.TxnRef);
        Assert.Equal(order.GrandTotal, txn.Amount);
    }

    [Fact]
    public async Task CreatePaymentUrl_EachClickGetsNewTxnRef()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var a = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, "1.2.3.4");
        await Task.Delay(5);
        var b = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, "garbage-ip");

        Assert.NotEqual(a!.TxnRef, b!.TxnRef);
        Assert.Equal("127.0.0.1", QueryOf(b.PaymentUrl)["vnp_IpAddr"]);
    }

    [Fact]
    public async Task CreatePaymentUrl_GuestWithWrongPhone_ReturnsNull()
    {
        var c = Create();
        var order = await PlaceAsync(c, userId: null);

        Assert.Null(await c.Pay.CreatePaymentUrlAsync(order.OrderCode, new OrderViewer(null, false, "0911111111"), null));
        Assert.NotNull(await c.Pay.CreatePaymentUrlAsync(order.OrderCode, new OrderViewer(null, false, "0900000000"), null));
    }

    [Fact]
    public async Task CreatePaymentUrl_RejectsOtherMethods_CancelledPaidAndMissingConfig()
    {
        var c = Create();
        var cod = await PlaceAsync(c, "COD");
        await Assert.ThrowsAsync<BusinessException>(() => c.Pay.CreatePaymentUrlAsync(cod.OrderCode, Owner, null));

        var cancelled = await PlaceAsync(c);
        await c.Orders.UpdateStatusAsync(cancelled.OrderCode, "Cancelled", null, "A");
        await Assert.ThrowsAsync<BusinessException>(() => c.Pay.CreatePaymentUrlAsync(cancelled.OrderCode, Owner, null));

        var paid = await PlaceAsync(c);
        await c.Orders.ConfirmPaymentAsync(paid.OrderCode, null, "A");
        await Assert.ThrowsAsync<BusinessException>(() => c.Pay.CreatePaymentUrlAsync(paid.OrderCode, Owner, null));

        var noConfig = Create(configured: false);
        var o = await PlaceAsync(noConfig);
        await Assert.ThrowsAsync<BusinessException>(() => noConfig.Pay.CreatePaymentUrlAsync(o.OrderCode, Owner, null));
    }

    // ───────────── Kết quả cổng báo về ─────────────

    [Fact]
    public async Task Callback_Success_MarksPaid_WritesHistory_AndQueuesPaymentMail()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, null);

        var r = await c.Pay.HandleCallbackAsync(Callback(pay!.TxnRef, pay.Amount));

        Assert.Equal("00", r.RspCode);
        Assert.True(r.Success);
        Assert.Equal("Paid", r.PaymentStatus);
        Assert.Equal(order.OrderCode, r.OrderCode);

        var saved = await c.Db.Set<Order>().Include(o => o.Histories).SingleAsync(o => o.OrderCode == order.OrderCode);
        Assert.Equal("Paid", saved.PaymentStatus);
        Assert.Equal("Pending", saved.OrderStatus);   // trả tiền không tự đổi trạng thái giao hàng
        var h = saved.Histories.Last();
        Assert.Equal("Đã xác nhận thanh toán", h.Status);
        Assert.Equal(VnPayService.GatewayActor, h.ChangedBy);
        Assert.Contains("14226112", h.Note);
        Assert.Contains($"{order.GrandTotal.ToString("#,##0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))}đ", h.Note);   // tiền kiểu Việt: 500.000đ

        var txn = await c.Db.Set<PaymentTransaction>().SingleAsync();
        Assert.Equal(PaymentTransaction.StatusSucceeded, txn.Status);
        Assert.Equal("14226112", txn.ProviderTransactionNo);
        Assert.Equal(new DateTime(2026, 12, 7, 7, 30, 15, DateTimeKind.Utc), txn.PaidAt);

        Assert.Contains(c.Events.Of<OrderMailRequested>(), m => m.Kind == OrderMailRequested.PaymentReceived && m.OrderId == order.Id);
    }

    [Fact]
    public async Task Callback_SentTwice_IpnAndReturn_OnlyRecordedOnce()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, null);
        var q = Callback(pay!.TxnRef, pay.Amount);

        await c.Pay.HandleCallbackAsync(q);
        var again = await c.Pay.HandleCallbackAsync(q);

        Assert.Equal("02", again.RspCode);
        Assert.True(again.Success);
        var saved = await c.Db.Set<Order>().Include(o => o.Histories).SingleAsync(o => o.OrderCode == order.OrderCode);
        Assert.Single(saved.Histories, x => x.Status == "Đã xác nhận thanh toán");
        Assert.Single(c.Events.Of<OrderMailRequested>(), m => m.Kind == OrderMailRequested.PaymentReceived);
    }

    [Fact]
    public async Task Callback_BadSignature_OrWrongMerchant_Returns97_AndChangesNothing()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, null);

        var forged = await c.Pay.HandleCallbackAsync(Callback(pay!.TxnRef, pay.Amount, secret: "khoa-gia"));
        var otherShop = await c.Pay.HandleCallbackAsync(Callback(pay.TxnRef, pay.Amount, tmn: "SHOPKHAC"));
        var tampered = Callback(pay.TxnRef, pay.Amount);
        tampered["vnp_ResponseCode"] = "00";
        tampered["vnp_Amount"] = "100";   // sửa sau khi ký
        var edited = await c.Pay.HandleCallbackAsync(tampered);

        Assert.Equal("97", forged.RspCode);
        Assert.Equal("97", otherShop.RspCode);
        Assert.Equal("97", edited.RspCode);
        Assert.Equal("Unpaid", (await c.Db.Set<Order>().SingleAsync(o => o.OrderCode == order.OrderCode)).PaymentStatus);
        Assert.Equal(PaymentTransaction.StatusPending, (await c.Db.Set<PaymentTransaction>().SingleAsync()).Status);
    }

    [Fact]
    public async Task Callback_AmountMismatch_Returns04_UnknownTxn_Returns01()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, null);

        Assert.Equal("04", (await c.Pay.HandleCallbackAsync(Callback(pay!.TxnRef, pay.Amount - 1000))).RspCode);
        Assert.Equal("01", (await c.Pay.HandleCallbackAsync(Callback("KHONGCO123", pay.Amount))).RspCode);
        Assert.Equal("Unpaid", (await c.Db.Set<Order>().SingleAsync(o => o.OrderCode == order.OrderCode)).PaymentStatus);
    }

    [Fact]
    public async Task Callback_CustomerCancelledAtVnPay_KeepsUnpaid_WithReason_ThenRetrySucceeds()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var first = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, null);

        var cancel = await c.Pay.HandleCallbackAsync(Callback(first!.TxnRef, first.Amount, response: "24", status: "02"));

        Assert.Equal("00", cancel.RspCode);          // đã ghi nhận kết quả (thất bại) — VNPay không cần gửi lại
        Assert.False(cancel.Success);
        Assert.Equal("Unpaid", cancel.PaymentStatus);
        Assert.Equal("Khách hủy giao dịch", cancel.Reason);

        await Task.Delay(5);
        var second = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, null);
        var ok = await c.Pay.HandleCallbackAsync(Callback(second!.TxnRef, second.Amount));

        Assert.True(ok.Success);
        Assert.Equal("Paid", ok.PaymentStatus);
        var statuses = await c.Db.Set<PaymentTransaction>().OrderBy(t => t.Id).Select(t => t.Status).ToListAsync();
        Assert.Equal(new[] { PaymentTransaction.StatusFailed, PaymentTransaction.StatusSucceeded }, statuses);
        var saved = await c.Db.Set<Order>().Include(o => o.Histories).SingleAsync(o => o.OrderCode == order.OrderCode);
        Assert.Contains(saved.Histories, x => x.Status == "Thanh toán VNPay không thành công" && x.Note == "Khách hủy giao dịch");
    }

    [Fact]
    public async Task Callback_PaidAfterOrderWasCancelled_RecordsMoney_AndFlagsRefund()
    {
        var c = Create();
        var order = await PlaceAsync(c);
        var pay = await c.Pay.CreatePaymentUrlAsync(order.OrderCode, Owner, null);
        await c.Orders.UpdateStatusAsync(order.OrderCode, "Cancelled", "Hết hàng", "Admin (Admin)");

        var r = await c.Pay.HandleCallbackAsync(Callback(pay!.TxnRef, pay.Amount));

        Assert.True(r.Success);
        var saved = await c.Db.Set<Order>().Include(o => o.Histories).SingleAsync(o => o.OrderCode == order.OrderCode);
        Assert.Equal("Paid", saved.PaymentStatus);
        Assert.Contains("cần hoàn tiền", saved.Histories.Last().Note);
        Assert.DoesNotContain(c.Events.Of<OrderMailRequested>(), m => m.Kind == OrderMailRequested.PaymentReceived);
    }

    [Theory]
    [InlineData("24", "Khách hủy giao dịch")]
    [InlineData("51", "Tài khoản không đủ số dư")]
    [InlineData("11", "Hết thời gian chờ thanh toán")]
    [InlineData("42", "Giao dịch không thành công (mã 42)")]
    public void Reason_TranslatesResponseCodes(string code, string expected) =>
        Assert.Equal(expected, VnPaySigner.Reason(code));
}
