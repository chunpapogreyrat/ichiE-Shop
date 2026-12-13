using IchiEShop.Testing;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using IchiEShop.Contracts.Catalog;
using IchiEShop.Contracts.Identity;
using IchiEShop.Contracts.Inventory;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Contracts.Ordering;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Test.TestSupport;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Test.Integration;

/// <summary>
/// All integration tests in one class so xUnit runs them sequentially
/// (single test runner instance → no DB race conditions).
/// </summary>
[Collection("Integration")]
public class ApiIntegrationTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly ApiTestFactory _factory;

    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ApiIntegrationTests(ApiTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    // ─────────────────────── helpers ───────────────────────────

    private void SetBearer(string? token)
    {
        _client.DefaultRequestHeaders.Authorization = token is null
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    private static JsonElement GetData(JsonDocument doc) => doc.RootElement.GetProperty("data");
    private static bool GetSuccess(JsonDocument doc) => doc.RootElement.GetProperty("success").GetBoolean();

    // ─────────────────────── tests ─────────────────────────────

    /// <summary>Microservice G1: Core có /health cho Gateway/Docker kiểm, và trả lại đúng mã tương quan Gateway gửi tới.</summary>
    [Fact]
    public async Task Health_AndCorrelationId_FromGateway_Echoed()
    {
        SetBearer(null);
        using var req = new HttpRequestMessage(HttpMethod.Get, "/health");
        req.Headers.Add("X-Correlation-Id", "gw-0123abc");
        var resp = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("gw-0123abc", resp.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("nosniff", resp.Headers.GetValues("X-Content-Type-Options").Single());
    }

    /// <summary>
    /// h) Place order for product #2:
    ///    – GrandTotal == unitPrice×2 + shippingFee
    ///    – Core KHÔNG tự trừ tồn (microservice G3): phát OrderPlaced cho Inventory; tồn ở Core chỉ đổi khi Inventory báo
    ///      ProductStockChanged.
    /// </summary>
    [Fact]
    public async Task CreateOrder_Public_ComputesGrandTotal()
    {
        SetBearer(null);

        // Giá + tồn của sản phẩm #2 lấy từ bản sao danh mục ở Core (microservice G4 — bản gốc ở Catalog service)
        var before = (await ReplicaAsync(2))!;
        var unitPrice = before.SalePrice ?? before.Price;
        var stockBefore = before.StockQuantity;
        var soldBefore = before.SoldCount;
        Assert.True(stockBefore >= 2, "Product #2 must have ≥2 stock to test ordering.");

        // Place order
        var qty = 2;
        var orderResp = await _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "Test Buyer",
            recipientPhone = "0909123456",
            shippingAddress = "123 Test Street, HCM",
            items = new[] { new { productId = 2, quantity = qty } }
        });
        Assert.Equal(HttpStatusCode.Created, orderResp.StatusCode);

        var orderDoc = await JsonDocument.ParseAsync(await orderResp.Content.ReadAsStreamAsync());
        var orderData = GetData(orderDoc);

        var subtotal = unitPrice * qty;
        var expectedShipping = subtotal >= 500_000m ? 0m : 30_000m;
        var expectedGrandTotal = subtotal + expectedShipping;

        Assert.Equal(expectedGrandTotal, orderData.GetProperty("grandTotal").GetDecimal());

        // Saga: yêu cầu Inventory giữ đúng 2 sản phẩm #2; tồn ở Core chưa đổi (chờ Inventory).
        var orderId = orderData.GetProperty("id").GetInt32();
        var placed = (await BusWait.PublishedAsync<OrderPlaced>(_factory.Services.GetTestHarness(), m => m.OrderId == orderId)).Single();
        Assert.Equal(orderData.GetProperty("orderCode").GetString(), placed.OrderCode);
        var line = Assert.Single(placed.Lines);
        Assert.Equal((2, qty), (line.ProductId, line.Quantity));
        var after = (await ReplicaAsync(2))!;
        Assert.Equal(stockBefore, after.StockQuantity);
        // Lượt bán: Core cộng ngay trên bản sao và báo Catalog (ProductSalesChanged) để Catalog sắp "Bán chạy".
        Assert.Equal(soldBefore + qty, after.SoldCount);
        var sales = (await BusWait.PublishedAsync<ProductSalesChanged>(_factory.Services.GetTestHarness(), m => m.OrderId == orderId)).Single();
        Assert.Equal((2, qty), (sales.Items.Single().ProductId, sales.Items.Single().QuantityDelta));
    }

    /// <summary>
    /// Sprint B3 (vá R5): chọn "Giao hàng hỏa tốc" phải bị tính phí 55.000đ dù đơn đủ điều kiện miễn ship
    /// tiêu chuẩn (≥500.000đ) — trước đây server luôn tính như giao hàng tiêu chuẩn, bỏ qua lựa chọn của khách.
    /// </summary>
    [Fact]
    public async Task CreateOrder_ExpressShipping_ChargesFullFee_EvenOnLargeOrder()
    {
        SetBearer(null);
        var before = (await ReplicaAsync(3))!;
        var unitPrice = before.SalePrice ?? before.Price;
        var stockBefore = before.StockQuantity;
        // Đặt đủ số lượng để vượt ngưỡng miễn ship 500.000đ (nếu 1 sản phẩm chưa đủ) — vẫn phải bị tính phí hỏa tốc.
        var qty = Math.Max(1, (int)Math.Ceiling(500_000m / Math.Max(unitPrice, 1) ) );
        qty = Math.Min(qty, Math.Max(stockBefore, 1));
        Assert.True(stockBefore >= qty, "Product #3 must have enough stock for this test.");

        var orderResp = await _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "Express Buyer",
            recipientPhone = "0909123457",
            shippingAddress = "123 Test Street, HCM",
            shippingMethod = "Giao hàng hỏa tốc",
            items = new[] { new { productId = 3, quantity = qty } }
        });
        Assert.Equal(HttpStatusCode.Created, orderResp.StatusCode);
        var orderData = GetData(await JsonDocument.ParseAsync(await orderResp.Content.ReadAsStreamAsync()));

        var subtotal = unitPrice * qty;
        Assert.Equal(55_000m, orderData.GetProperty("shippingFee").GetDecimal());
        Assert.Equal(subtotal + 55_000m, orderData.GetProperty("grandTotal").GetDecimal());
        Assert.Equal("Giao hàng hỏa tốc", orderData.GetProperty("shippingMethod").GetString());
    }

    /// <summary>
    /// i) POST /api/coupons/validate → mã hợp lệ thì valid + discount > 0.
    /// Tự tạo mã riêng với hạn rất xa thay vì dùng mã seed (GUNDAM15 hết hạn 30/09/2026 → test từng đỏ chỉ vì qua ngày).
    /// </summary>
    [Fact]
    public async Task ValidateCoupon_ActiveCoupon_ReturnsDiscount()
    {
        SetBearer(TestTokens.Admin());
        var code = "IT" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var created = await _client.PostAsJsonAsync("/api/coupons", new
        {
            code, description = "Integration test", discountType = "Percent", discountValue = 15m,
            minOrderAmount = 300_000m, expiryDate = DateTime.UtcNow.AddYears(5), status = "Active"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/coupons/validate", new { code, subtotal = 1_000_000m });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
        Assert.True(GetSuccess(doc));
        var data = GetData(doc);
        Assert.True(data.GetProperty("valid").GetBoolean(), "Mã vừa tạo phải hợp lệ");
        Assert.Equal(150_000m, data.GetProperty("discountAmount").GetDecimal());
    }

    /// <summary>j) GET /api/coupons: no token → 401; admin token → 200.</summary>
    [Fact]
    public async Task GetCoupons_NoToken_401_AdminToken_200()
    {
        SetBearer(null);
        var unauth = await _client.GetAsync("/api/coupons");
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

        SetBearer(TestTokens.Admin());
        var auth = await _client.GetAsync("/api/coupons");
        Assert.Equal(HttpStatusCode.OK, auth.StatusCode);
        SetBearer(null);
    }

    /// <summary>n) Revenue: chỉ Admin; trả về đủ số tháng liên tục.</summary>
    [Fact]
    public async Task Revenue_AdminOnly_ReturnsContinuousMonths()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/revenue")).StatusCode);
        SetBearer(TestTokens.Khach());
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/revenue")).StatusCode);

        SetBearer(TestTokens.Admin());
        var resp = await _client.GetAsync("/api/revenue?months=6");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var data = GetData(await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync()));
        Assert.Equal(6, data.GetProperty("months").GetArrayLength());
        Assert.True(data.GetProperty("totalRevenue").GetDecimal() >= 0);
        SetBearer(null);
    }

    /// <summary>Sprint B6 (R7, R8): chỉ Admin/Staff xác nhận thanh toán; lịch sử ghi đúng người thao tác lấy từ token.</summary>
    [Fact]
    public async Task Orders_ConfirmPayment_AdminOnly_RecordsActorFromToken()
    {
        SetBearer(TestTokens.Khach());
        var placed = await _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "Khach IT pay",
            recipientPhone = "0909123456",
            shippingAddress = "1 Test Street",
            paymentMethod = "BANK",
            items = new[] { new { productId = 3, quantity = 1 } }
        });
        Assert.Equal(HttpStatusCode.Created, placed.StatusCode);
        var created = GetData(await JsonDocument.ParseAsync(await placed.Content.ReadAsStreamAsync()));
        var code = created.GetProperty("orderCode").GetString()!;
        Assert.Equal("Khách hàng", created.GetProperty("histories")[0].GetProperty("changedBy").GetString());

        // Khách không tự xác nhận thanh toán được.
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PutAsJsonAsync($"/api/orders/{code}/payment", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PutAsJsonAsync($"/api/orders/{code}/refund", new { note = "x" })).StatusCode);

        SetBearer(TestTokens.Admin());
        var ok = await _client.PutAsJsonAsync($"/api/orders/{code}/payment", new { note = "GD IT-001" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var paid = GetData(await JsonDocument.ParseAsync(await ok.Content.ReadAsStreamAsync()));
        Assert.Equal("Paid", paid.GetProperty("paymentStatus").GetString());
        var last = paid.GetProperty("histories").EnumerateArray().Last();
        Assert.Equal("GD IT-001", last.GetProperty("note").GetString());
        Assert.EndsWith("(Admin)", last.GetProperty("changedBy").GetString());

        // Xác nhận lần 2 → 400; dọn: hủy đơn để hoàn kho.
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync($"/api/orders/{code}/payment", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/orders/{code}/status", new { status = "Cancelled" })).StatusCode);
        // Đơn đã trả tiền bị hủy → ghi nhận hoàn tiền: thiếu ghi chú 400, đủ thì 200, lần hai 400.
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync($"/api/orders/{code}/refund", new { note = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/orders/{code}/refund", new { note = "Hoàn IT-001" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync($"/api/orders/{code}/refund", new { note = "Hoàn IT-001" })).StatusCode);
        SetBearer(null);
    }

    /// <summary>
    /// Thanh toán VNPay đi hết đường thật qua HTTP: khách vãng lai đặt đơn → xin đường dẫn (sai SĐT 404) → "VNPay" gọi IPN
    /// bằng query đã ký (khoảng trắng mã hóa "+") → đơn Paid, IPN trả đúng JSON {"RspCode","Message"} không bị bọc →
    /// trang quay về gọi lần 2 không ghi trùng → không xin đường dẫn được nữa.
    /// </summary>
    [Fact]
    public async Task VnPay_GuestPaysThroughIpn_EndToEnd()
    {
        SetBearer(null);
        const string phone = "0909555666";
        var placed = await _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "Khach IT vnpay", recipientPhone = phone, shippingAddress = "1 Test Street",
            paymentMethod = "VNPAY", items = new[] { new { productId = 3, quantity = 1 } }
        });
        Assert.Equal(HttpStatusCode.Created, placed.StatusCode);
        var order = GetData(await JsonDocument.ParseAsync(await placed.Content.ReadAsStreamAsync()));
        var code = order.GetProperty("orderCode").GetString()!;
        var total = order.GetProperty("grandTotal").GetDecimal();

        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PostAsJsonAsync($"/api/payments/vnpay/{code}", new { phone = "0911000000" })).StatusCode);
        var created = await _client.PostAsJsonAsync($"/api/payments/vnpay/{code}", new { phone, clientIp = "203.0.113.9" });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var pay = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync()));
        var url = pay.GetProperty("paymentUrl").GetString()!;
        var txnRef = pay.GetProperty("txnRef").GetString()!;

        var sent = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(url).Query)
            .ToDictionary(k => k.Key, k => (string?)k.Value.ToString());
        Assert.True(IchiEShop.Application.Common.VnPaySigner.Verify(sent, ApiTestFactory.VnPaySecret));
        Assert.Equal(((long)total * 100).ToString(), sent["vnp_Amount"]);
        Assert.Equal(ApiTestFactory.VnPayTmnCode, sent["vnp_TmnCode"]);

        // Dữ liệu "VNPay gửi về" — ký đúng như cổng làm (query đã URL-encode, khoảng trắng thành "+").
        var back = new Dictionary<string, string?>
        {
            ["vnp_Amount"] = sent["vnp_Amount"], ["vnp_BankCode"] = "NCB", ["vnp_CardType"] = "ATM",
            ["vnp_OrderInfo"] = "Thanh toan don hang " + code, ["vnp_PayDate"] = "20261207143015",
            ["vnp_ResponseCode"] = "00", ["vnp_TmnCode"] = ApiTestFactory.VnPayTmnCode, ["vnp_TransactionNo"] = "14226112",
            ["vnp_TransactionStatus"] = "00", ["vnp_TxnRef"] = txnRef,
        };
        var data = IchiEShop.Application.Common.VnPaySigner.BuildData(back);
        Assert.Contains("vnp_OrderInfo=Thanh+toan+don+hang+", data);
        var qs = data + "&vnp_SecureHash=" + IchiEShop.Application.Common.VnPaySigner.HmacSha512(ApiTestFactory.VnPaySecret, data);

        var ipn = await _client.GetAsync("/api/payments/vnpay/ipn?" + qs);
        Assert.Equal(HttpStatusCode.OK, ipn.StatusCode);
        Assert.Equal("{\"RspCode\":\"00\",\"Message\":\"Confirm Success\"}", await ipn.Content.ReadAsStringAsync());

        var ret = await _client.GetAsync("/api/payments/vnpay/return?" + qs);
        var retData = GetData(await JsonDocument.ParseAsync(await ret.Content.ReadAsStreamAsync()));
        Assert.Equal("02", retData.GetProperty("rspCode").GetString());   // IPN đã xử lý trước
        Assert.True(retData.GetProperty("success").GetBoolean());
        Assert.Equal("Paid", retData.GetProperty("paymentStatus").GetString());

        var view = await _client.GetAsync($"/api/orders/{code}?phone={phone}");
        var viewed = GetData(await JsonDocument.ParseAsync(await view.Content.ReadAsStreamAsync()));
        Assert.Equal("Paid", viewed.GetProperty("paymentStatus").GetString());
        Assert.Single(viewed.GetProperty("histories").EnumerateArray(),
            h => h.GetProperty("changedBy").GetString() == "Cổng VNPay");

        // Đã trả tiền → không xin đường dẫn được nữa; IPN không chữ ký → 97.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.PostAsJsonAsync($"/api/payments/vnpay/{code}", new { phone })).StatusCode);
        Assert.Equal("{\"RspCode\":\"97\",\"Message\":\"Invalid signature\"}",
            await (await _client.GetAsync("/api/payments/vnpay/ipn")).Content.ReadAsStringAsync());

        // Dọn: hủy đơn để hoàn kho
        SetBearer(TestTokens.Admin());
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/orders/{code}/status", new { status = "Cancelled" })).StatusCode);
        SetBearer(null);
    }

    /// <summary>o) Khách tự hủy đơn của mình: 401 khi chưa đăng nhập, 404 với đơn người khác, 200 rồi 400 khi hủy lại.</summary>
    [Fact]
    public async Task Orders_CustomerCancel_OwnPendingOnly()
    {
        SetBearer(TestTokens.Khach());      // đơn được gắn với khách theo TOKEN
        var placed = await _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "Khach IT",
            recipientPhone = "0909123456",
            shippingAddress = "1 Test Street",
            items = new[] { new { productId = 3, quantity = 1 } }
        });
        Assert.Equal(HttpStatusCode.Created, placed.StatusCode);
        var code = GetData(await JsonDocument.ParseAsync(await placed.Content.ReadAsStreamAsync())).GetProperty("orderCode").GetString()!;

        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PutAsJsonAsync($"/api/orders/{code}/cancel", new { })).StatusCode);

        SetBearer(TestTokens.Admin());      // admin không phải chủ đơn → 404, không lộ sự tồn tại
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync($"/api/orders/{code}/cancel", new { })).StatusCode);

        SetBearer(TestTokens.Khach());
        var ok = await _client.PutAsJsonAsync($"/api/orders/{code}/cancel", new { reason = "Đổi ý" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("Cancelled", GetData(await JsonDocument.ParseAsync(await ok.Content.ReadAsStreamAsync())).GetProperty("orderStatus").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync($"/api/orders/{code}/cancel", new { })).StatusCode);
        SetBearer(null);
    }

    /// <summary>r) Tra cứu đơn theo mã KHÔNG còn công khai: chủ đơn/Staff xem được; khách vãng lai cần đúng SĐT; người khác → 404.
    /// Đồng thời userId client gửi lên khi đặt hàng bị bỏ qua (chống gắn đơn giả vào tài khoản người khác).</summary>
    [Fact]
    public async Task Orders_LookupByCode_RequiresOwnerStaffOrMatchingPhone_AndUserIdBodyIgnored()
    {
        // 1) Khách vãng lai đặt đơn, cố gắn đơn vào tài khoản khách (userId trong body phải bị bỏ qua).
        var khachId = "demo-user";   // Id cố định của tài khoản mẫu khach (tài khoản giờ ở Identity service)

        SetBearer(null);
        var placed = await _client.PostAsJsonAsync("/api/orders", new
        {
            userId = khachId,
            recipientName = "Vang Lai IT",
            recipientPhone = "0977 123 456",
            shippingAddress = "9 Test Street",
            items = new[] { new { productId = 4, quantity = 1 } }
        });
        Assert.Equal(HttpStatusCode.Created, placed.StatusCode);
        var code = GetData(await JsonDocument.ParseAsync(await placed.Content.ReadAsStreamAsync())).GetProperty("orderCode").GetString()!;
        Assert.Matches("^ICE\\d{12}$", code);                    // ICE + yyMMdd + 6 số ngẫu nhiên

        // 2) Khách vãng lai: chỉ mã → 404; sai SĐT → 404; đúng SĐT (kể cả định dạng khác) → 200.
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/orders/{code}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/orders/{code}?phone=0900000000")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/orders/{code}?phone=123")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/orders/{code}?phone=0977123456")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/orders/{code}?phone=%2B84977123456")).StatusCode);

        // 3) Đơn KHÔNG bị gắn vào khách → khách không thấy trong lịch sử, cũng không xem/hủy được.
        SetBearer(TestTokens.Khach());
        var mine = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/orders/mine")).Content.ReadAsStreamAsync());
        Assert.DoesNotContain(GetData(mine).EnumerateArray(), o => o.GetProperty("orderCode").GetString() == code);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/orders/{code}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync($"/api/orders/{code}/cancel", new { })).StatusCode);

        // 4) Staff/Admin xem được mọi đơn; đơn seed của khách: chủ đơn xem được, người lạ thì không.
        SetBearer(TestTokens.Admin());
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/orders/{code}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/orders/NOPE-000")).StatusCode);

        SetBearer(TestTokens.Khach());
        var own = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/orders/mine")).Content.ReadAsStreamAsync());
        var ownCode = GetData(own).EnumerateArray().First().GetProperty("orderCode").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/orders/{ownCode}")).StatusCode);

        // Khách khác (vừa đăng ký ở Identity — Core chưa từng thấy) → Core thêm bản sao từ token.
        SetBearer(TestTokens.Create("other-" + Guid.NewGuid().ToString("N")[..8], "other@ichie.test", "Customer", "Nguoi La"));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/orders/{ownCode}")).StatusCode);   // khách khác không xem được đơn của khach
        SetBearer(null);
    }

    /// <summary>s) Đánh giá sản phẩm: phải đăng nhập, đã mua & nhận hàng (đơn Completed), mỗi khách 1 lần / sản phẩm.
    /// Seed: khach có đơn Completed chứa sản phẩm 9 và đơn Delivering chứa sản phẩm 1, 12.</summary>
    [Fact]
    public async Task Reviews_RequireLogin_Purchase_AndOnePerProduct()
    {
        var body = new { rating = 5, content = "Rất hài lòng với sản phẩm này" };

        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsJsonAsync("/api/products/9/reviews", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/products/9/reviews/eligibility")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/products/9/reviews")).StatusCode);     // xem đánh giá vẫn công khai

        SetBearer(TestTokens.Khach());
        // Đơn còn Delivering → chưa được đánh giá SP 1; SP chưa từng mua → không được.
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/products/1/reviews", body)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/products/5/reviews", body)).StatusCode);
        var notYet = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/products/1/reviews/eligibility")).Content.ReadAsStreamAsync()));
        Assert.False(notYet.GetProperty("canReview").GetBoolean());

        // Sản phẩm 9 (đơn Completed) → được; body sai (rating 9) → 400 (validation).
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/products/9/reviews", new { rating = 9, content = "ok ok ok" })).StatusCode);
        var eligible = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/products/9/reviews/eligibility")).Content.ReadAsStreamAsync()));
        Assert.True(eligible.GetProperty("canReview").GetBoolean());

        var created = await _client.PostAsJsonAsync("/api/products/9/reviews", new { rating = 5, content = "Rất hài lòng với sản phẩm này", authorName = "Tên giả" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var review = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync()));
        Assert.Equal("Nguyễn Văn Khách", review.GetProperty("authorName").GetString());   // tên lấy từ tài khoản, không tin body

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/products/9/reviews", body)).StatusCode);   // đã đánh giá rồi
        SetBearer(null);
    }

    /// <summary>p) Sổ địa chỉ / yêu thích / voucher khả dụng: cần đăng nhập, dữ liệu tách theo từng user.</summary>
    [Fact]
    public async Task Account_Addresses_Wishlist_Vouchers_AuthAndIsolation()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/addresses")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/wishlist/ids")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/coupons/available")).StatusCode);

        SetBearer(TestTokens.Khach());
        var created = await _client.PostAsJsonAsync("/api/addresses", new
        {
            recipientName = "Khach IT", phone = "0909123456", province = "TP. Hồ Chí Minh", district = "Quận 1", addressLine = "1 Test"
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var addr = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync()));
        var addrId = addr.GetProperty("id").GetInt32();
        Assert.False(addr.GetProperty("isDefault").GetBoolean());   // khách seed đã có địa chỉ mặc định
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/addresses", new { recipientName = "", phone = "x", addressLine = "" })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsync("/api/wishlist/2", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsync("/api/wishlist/999999", null)).StatusCode);
        var ids = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/wishlist/ids")).Content.ReadAsStreamAsync());
        Assert.Contains(GetData(ids).EnumerateArray(), e => e.GetInt32() == 2);
        var items = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/wishlist")).Content.ReadAsStreamAsync());
        Assert.Contains(GetData(items).EnumerateArray(), e => e.GetProperty("id").GetInt32() == 2);

        var vouchers = await _client.GetAsync("/api/coupons/available");
        Assert.Equal(HttpStatusCode.OK, vouchers.StatusCode);
        var vdoc = await JsonDocument.ParseAsync(await vouchers.Content.ReadAsStreamAsync());
        Assert.All(GetData(vdoc).EnumerateArray(), c => Assert.False(c.TryGetProperty("usedCount", out _)));   // không lộ số liệu nội bộ

        // Admin (user khác) không thấy / không sửa được dữ liệu của khách.
        SetBearer(TestTokens.Admin());
        var adminAddrs = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/addresses")).Content.ReadAsStreamAsync());
        Assert.Empty(GetData(adminAddrs).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"/api/addresses/{addrId}")).StatusCode);
        var adminIds = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/wishlist/ids")).Content.ReadAsStreamAsync());
        Assert.Empty(GetData(adminIds).EnumerateArray());

        // Dọn dẹp bằng chính khách.
        SetBearer(TestTokens.Khach());
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/addresses/{addrId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync("/api/wishlist/2")).StatusCode);
        SetBearer(null);
    }

    /// <summary>q) Dashboard: cần Admin/Staff; Staff không thấy doanh thu, Admin thấy; chuông thông báo cho cả hai.</summary>
    [Fact]
    public async Task Dashboard_AdminSeesRevenue_StaffDoesNot_CustomerForbidden()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/dashboard")).StatusCode);
        SetBearer(TestTokens.Khach());
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/dashboard/notifications")).StatusCode);

        SetBearer(TestTokens.Admin());
        var adminResp = await _client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.OK, adminResp.StatusCode);
        var adminData = GetData(await JsonDocument.ParseAsync(await adminResp.Content.ReadAsStreamAsync()));
        Assert.NotEqual(JsonValueKind.Null, adminData.GetProperty("revenueThisMonth").ValueKind);
        Assert.True(adminData.GetProperty("productsInStock").GetInt32() > 0);
        Assert.True(adminData.GetProperty("customers").GetInt32() >= 1);
        Assert.NotEmpty(adminData.GetProperty("categoryShares").EnumerateArray());

        SetBearer(TestTokens.Create("staff-" + Guid.NewGuid().ToString("N")[..8], "staff@ichie.test", "Staff", "Staff IT"));
        var staffResp = await _client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.OK, staffResp.StatusCode);
        var staffData = GetData(await JsonDocument.ParseAsync(await staffResp.Content.ReadAsStreamAsync()));
        Assert.Equal(JsonValueKind.Null, staffData.GetProperty("revenueThisMonth").ValueKind);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/dashboard/notifications")).StatusCode);
        SetBearer(null);
    }

    /// <summary>Sprint B5: quản trị banner qua HTTP thật trên SQL Server — cột IsActive có DEFAULT 1 nên kiểm thêm ở DB thật
    /// rằng banner tạo ở trạng thái tắt vẫn tắt (InMemory không áp giá trị mặc định của cột).</summary>
    [Fact]
    public async Task Banners_AdminLifecycle_InactiveStaysHidden_PublicSeesOnlyActive()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/banners/all")).StatusCode);

        SetBearer(TestTokens.Admin());
        using (var form = BannerForm("IT-banner-off", "/Products", isActive: false))
        {
            var created = await _client.PostAsync("/api/banners", form);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var data = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync()));
            var id = data.GetProperty("id").GetInt32();
            Assert.False(data.GetProperty("isActive").GetBoolean());

            // Khách không thấy banner đang tắt.
            SetBearer(null);
            var pub = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/banners")).Content.ReadAsStreamAsync()));
            Assert.DoesNotContain(pub.EnumerateArray(), b => b.GetProperty("id").GetInt32() == id);

            // Link nguy hiểm bị từ chối khi sửa.
            SetBearer(TestTokens.Admin());
            using var bad = BannerForm("x", "javascript:alert(1)", isActive: true, withFile: false);
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsync($"/api/banners/{id}", bad)).StatusCode);

            // Bật lên → khách thấy.
            using var on = BannerForm("IT-banner-on", "/Community", isActive: true, withFile: false);
            Assert.Equal(HttpStatusCode.OK, (await _client.PutAsync($"/api/banners/{id}", on)).StatusCode);
            SetBearer(null);
            var pub2 = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/banners")).Content.ReadAsStreamAsync()));
            Assert.Contains(pub2.EnumerateArray(), b => b.GetProperty("id").GetInt32() == id);

            // Dọn: xóa banner test.
            SetBearer(TestTokens.Admin());
            Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/banners/{id}")).StatusCode);
        }
        SetBearer(null);
    }

    // ─────────────────────── audit 2026-10-16 ───────────────────

    /// <summary>Đơn với phương thức thanh toán lạ / SĐT sai / số lượng vượt 99 → 400, không tạo đơn (trước đây "XYZ" được lưu nguyên).</summary>
    [Fact]
    public async Task CreateOrder_InvalidPaymentPhoneOrQuantity_400()
    {
        SetBearer(null);
        object Body(string pay, string phone, int qty) => new
        {
            recipientName = "IT audit", recipientPhone = phone, shippingAddress = "1 Test Street",
            paymentMethod = pay, items = new[] { new { productId = 3, quantity = qty } }
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/orders", Body("XYZ", "0909123456", 1))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/orders", Body("COD", "1", 1))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/orders", Body("COD", "0909123456", 100))).StatusCode);
    }

    /// <summary>Chuỗi quá dài ở các form công khai → 400 kèm thông báo tiếng Việt (trước đây lỗi lưu CSDL → 500).</summary>
    [Fact]
    public async Task PublicForms_TooLongInput_400NotServerError()
    {
        SetBearer(null);
        var longText = new string('x', 600);
        var responses = new[]
        {
            await _client.PostAsJsonAsync("/api/blog/submit", new { blogCategoryId = 1, title = longText, content = "abc" }),
            await _client.PostAsJsonAsync("/api/consignment/submit", new { name = longText, condition = "good" }),
            await _client.PostAsJsonAsync("/api/contact", new { fullName = "IT", message = "abc", email = longText + "@x.vn" })
        };
        foreach (var r in responses)
        {
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            var doc = await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync());
            Assert.Contains("không quá", doc.RootElement.GetProperty("errors").ToString());
        }
    }

    /// <summary>
    /// Nhiều người cùng đặt món cuối cùng: Core nhận các đơn (không 500 — trước đây DbUpdateConcurrencyException rơi vào
    /// "lỗi hệ thống") và phát OrderPlaced cho từng đơn; chọn ai được hàng là việc của Inventory (một đơn giữ được, các đơn
    /// kia tự hủy — xem InventorySagaTests của IchiEShop.Inventory.Test). Tồn ở Core không bị trừ trực tiếp.
    /// </summary>
    [Fact]
    public async Task CreateOrder_RaceForLastItem_AllHandedToInventory_NoServerError()
    {
        // Sản phẩm còn đúng 1 món — đưa vào bản sao như khi Catalog phát sự kiện sản phẩm mới.
        var productId = await PublishCatalogProductAsync(initialStock: 1);
        SetBearer(null);

        var tasks = Enumerable.Range(0, 6).Select(_ => _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "IT race", recipientPhone = "0909123456", shippingAddress = "1 Test Street",
            items = new[] { new { productId, quantity = 1 } }
        }));
        var codes = (await Task.WhenAll(tasks)).Select(r => r.StatusCode).ToList();

        Assert.All(codes, c => Assert.True(c is HttpStatusCode.Created or HttpStatusCode.Conflict, $"Mã trả về: {(int)c}"));
        var created1 = codes.Count(c => c == HttpStatusCode.Created);
        Assert.True(created1 >= 1);
        await BusWait.PublishedAsync<OrderPlaced>(_factory.Services.GetTestHarness(),
            m => m.Lines.Any(l => l.ProductId == productId), count: created1);
        Assert.Equal(1, (await ReplicaAsync(productId))!.StockQuantity);
    }

    // ─────────────────────── bình luận sản phẩm ───────────────────

    /// <summary>Khách hỏi → admin thấy ở mục chờ trả lời → trả lời → khách nhận đúng một thư có liên kết tới cuộc trò chuyện.</summary>
    [Fact]
    public async Task ProductComment_ShopReply_MailsCustomer()
    {
        async Task<JsonElement> Read(HttpResponseMessage resp)
        {
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            return GetData(await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync()));
        }
        var text = "IT hỏi " + Guid.NewGuid().ToString("N")[..8];
        const string url = "/api/products/5/comments";

        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsJsonAsync(url, new { content = text })).StatusCode);

        SetBearer(TestTokens.Khach());
        var question = (await Read(await _client.PostAsJsonAsync(url, new { content = text }))).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/comments/admin")).StatusCode);

        SetBearer(TestTokens.Admin());
        var waiting = $"/api/comments/admin?filter=waiting&search={Uri.EscapeDataString(text)}";
        Assert.Equal(1, (await Read(await _client.GetAsync(waiting))).GetProperty("totalItems").GetInt32());
        var reply = await Read(await _client.PostAsJsonAsync(url, new { content = "Shop trả lời đây ạ", parentId = question }));
        Assert.Equal(1, reply.GetProperty("notifiedCustomers").GetInt32());
        Assert.Equal(0, (await Read(await _client.GetAsync(waiting))).GetProperty("totalItems").GetInt32());
        SetBearer(null);

        var replyId = reply.GetProperty("id").GetInt32();
        await BusWait.ConsumedAsync<CommentReplyMailRequested>(_factory.Services.GetTestHarness(), m => m.ReplyId == replyId);
        var mail = Assert.Single(_factory.Mail.Full, m => m.Html.Contains($"#binh-luan-{question}"));
        Assert.Equal((await AccountAsync("demo-user")).Email, mail.To);
        Assert.Contains(text, WebUtility.HtmlDecode(mail.Html));
        Assert.Contains("Shop trả lời đây ạ", WebUtility.HtmlDecode(mail.Html));
    }

    private async Task<IchiEShop.UserDirectory.UserAccount> AccountAsync(string userId)
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IchiEShop.Infrastructure.Persistence.IchiEShopDbContext>()
            .Set<IchiEShop.UserDirectory.UserAccount>().AsNoTracking().SingleAsync(u => u.Id == userId);
    }

    // ─────────────────────── trang tĩnh (CNPM FR-12) ───────────────────

    /// <summary>5 trang mẫu được tạo khi khởi động; trang tắt trả 404; chỉ Admin/Staff được soạn.</summary>
    [Fact]
    public async Task StaticPages_SeededPublic_HiddenIs404_OnlyStaffCanWrite()
    {
        SetBearer(null);
        var list = await _client.GetFromJsonAsync<JsonElement>("/api/pages");
        var slugs = list.GetProperty("data").EnumerateArray().Select(p => p.GetProperty("slug").GetString()).ToList();
        Assert.Contains("chinh-sach-bao-mat", slugs);
        Assert.Contains("dieu-khoan-dich-vu", slugs);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/pages/chinh-sach-doi-tra")).StatusCode);

        var slug = $"it-trang-{Guid.NewGuid():N}"[..20];
        object Body(bool published) => new { title = "IT trang thử", slug, content = "## Mục\nNội dung", isPublished = published, showInFooter = false, position = 99 };

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsJsonAsync("/api/pages", Body(true))).StatusCode);
        SetBearer(TestTokens.Khach());
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PostAsJsonAsync("/api/pages", Body(true))).StatusCode);

        SetBearer(TestTokens.Admin());
        var created = await _client.PostAsJsonAsync("/api/pages", Body(true));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/pages", Body(true))).StatusCode);   // trùng slug

        SetBearer(null);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/pages/{slug}")).StatusCode);

        SetBearer(TestTokens.Admin());
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/pages/{id}", Body(false))).StatusCode);
        SetBearer(null);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/pages/{slug}")).StatusCode);

        SetBearer(TestTokens.Admin());
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/pages/{id}")).StatusCode);
        SetBearer(null);
    }

    // ─────────────────────── private helpers ───────────────────

    private static MultipartFormDataContent BannerForm(string alt, string link, bool isActive, bool withFile = true)
    {
        var content = new MultipartFormDataContent();
        if (withFile)
        {
            var bytes = new ByteArrayContent(ImageBytes("image/png"));
            bytes.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            content.Add(bytes, "file", "banner.png");
        }
        content.Add(new StringContent(alt), "alt");
        content.Add(new StringContent(link), "linkUrl");
        content.Add(new StringContent("99"), "position");
        content.Add(new StringContent(isActive ? "true" : "false"), "isActive");
        return content;
    }

    /// <summary>Vài byte có đúng chữ ký của loại ảnh khai báo (máy chủ kiểm magic bytes — audit 2026-10-16); loại khác trả byte rác.</summary>
    private static byte[] ImageBytes(string contentType) => contentType switch
    {
        "image/jpeg" => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 1, 0 },
        "image/png" => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D },
        "image/webp" => new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50, 0x56, 0x50, 0x38, 0x20 },
        _ => new byte[] { 1, 2, 3, 4 }
    };

    // ─────────────────────── microservice G2: bản sao tài khoản ───────────────────────────

    private async Task PublishAccountAsync(string id, string status, string stamp, DateTime stampChangedAt, DateTime changedAt)
    {
        var harness = _factory.Services.GetTestHarness();
        await harness.Bus.Publish(new UserAccountChanged
        {
            UserId = id, UserName = id, Email = $"{id}@ichie.test", FullName = "G2 " + id, Role = "Customer",
            Status = status, SecurityStamp = stamp, SecurityStampChangedAt = stampChangedAt, CreatedAt = changedAt, ChangedAt = changedAt
        });
        // Tự chờ (tối đa 15 giây) chứ không dùng harness.Consumed.Any(...): khi bus đã "nhàn rỗi" một lúc (các test HTTP chạy
        // trước không gửi tin nào), Any trả false ngay lập tức dù consumer chưa kịp xử lý.
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!harness.Consumed.Select<UserAccountChanged>(m =>
                   m.Context.Message.UserId == id && m.Context.Message.ChangedAt == changedAt).Any())
        {
            Assert.True(DateTime.UtcNow < deadline, "Core chưa nhận sự kiện UserAccountChanged sau 15 giây");
            await Task.Delay(50);
        }
    }

    private async Task<IchiEShop.UserDirectory.UserAccount?> DirectoryAsync(string id)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IchiEShop.Infrastructure.Persistence.IchiEShopDbContext>();
        return await db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
    }

    /// <summary>Token ký bằng khóa không phải của Identity service → 401 (Core chỉ tin khóa công khai của Identity).</summary>
    [Fact]
    public async Task Session_TokenSignedByForeignKey_401()
    {
        SetBearer(TestTokens.Create("demo-user", "khach", "Customer", signWith: TestTokens.ForeignKey()));
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/orders/mine")).StatusCode);
        SetBearer(null);
    }

    /// <summary>Tài khoản mới đăng ký ở Identity gọi Core trước khi sự kiện tới → Core vẫn nhận và thêm bản sao từ token.</summary>
    [Fact]
    public async Task Session_UnknownAccount_AddedFromToken()
    {
        var id = "g2new-" + Guid.NewGuid().ToString("N")[..8];
        SetBearer(TestTokens.Create(id, "g2new@ichie.test", "Customer", "Khach Moi G2"));
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/orders/mine")).StatusCode);

        var row = await DirectoryAsync(id);
        Assert.NotNull(row);
        Assert.Equal("Khach Moi G2", row!.FullName);
        Assert.Equal("Customer", row.Role);
        SetBearer(null);
    }

    /// <summary>
    /// Sprint C3 sau khi tách Identity: sự kiện UserAccountChanged (qua bus) khóa tài khoản → token bị từ chối; đổi dấu bảo
    /// mật → token cũ bị từ chối, token mới dùng được; sự kiện cũ đến trễ bị bỏ qua; token MỚI hơn bản sao được nhận.
    /// </summary>
    [Fact]
    public async Task Session_EventsFromIdentity_LockAndRevokeOldTokens()
    {
        var id = "g2ev-" + Guid.NewGuid().ToString("N")[..8];
        var t0 = DateTime.UtcNow.AddMinutes(-10);
        var t1 = TestTokens.Create(id, id, "Customer", stamp: "s1", issuedAt: t0.AddMinutes(1));
        await PublishAccountAsync(id, "Active", "s1", t0, t0);
        SetBearer(t1);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/orders/mine")).StatusCode);

        // Admin khóa ở Identity → Core nhận sự kiện → token đang dùng bị từ chối.
        await PublishAccountAsync(id, "Locked", "s1", t0, t0.AddMinutes(2));
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/orders/mine")).StatusCode);

        // Mở khóa + đổi mật khẩu (dấu s2) → token cũ (s1, phát trước lúc đổi) bị từ chối, token mới (s2) dùng được.
        var changed = t0.AddMinutes(5);
        await PublishAccountAsync(id, "Active", "s2", changed, changed);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/orders/mine")).StatusCode);
        var t2 = TestTokens.Create(id, id, "Customer", stamp: "s2", issuedAt: changed.AddSeconds(2));
        SetBearer(t2);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/orders/mine")).StatusCode);

        // Sự kiện cũ (khóa, ChangedAt trước đó) đến trễ → bỏ qua.
        await PublishAccountAsync(id, "Locked", "s1", t0, t0.AddMinutes(3));
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/orders/mine")).StatusCode);

        // Token phát SAU mốc đổi dấu mà Core biết (vd vừa đổi mật khẩu, sự kiện chưa tới) → nhận, cập nhật bản sao;
        // từ đó token s2 (cũ hơn) hết hiệu lực.
        var t3 = TestTokens.Create(id, id, "Customer", stamp: "s3", issuedAt: changed.AddMinutes(1));
        SetBearer(t3);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/orders/mine")).StatusCode);
        Assert.Equal("s3", (await DirectoryAsync(id))!.SecurityStamp);
        SetBearer(t2);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/orders/mine")).StatusCode);
        SetBearer(null);
    }

    // ─────────────────────── microservice G3: saga đặt hàng với Inventory ───────────────────────────

    private async Task<(int Id, string Code)> PlaceGuestOrderAsync(int productId, int quantity, string? coupon = null)
    {
        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "IT saga", recipientPhone = "0909123456", shippingAddress = "1 Test Street", couponCode = coupon,
            items = new[] { new { productId, quantity } }
        });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var data = GetData(await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync()));
        return (data.GetProperty("id").GetInt32(), data.GetProperty("orderCode").GetString()!);
    }

    private async Task<JsonElement> OrderAsAdminAsync(string code)
    {
        SetBearer(TestTokens.Admin());
        var data = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/orders/{code}")).Content.ReadAsStreamAsync()));
        SetBearer(null);
        return data;
    }

    /// <summary>Inventory giữ được hàng → đơn ghi lịch sử "Kho đã giữ hàng" (một lần, dù sự kiện tới lặp).</summary>
    [Fact]
    public async Task Saga_StockReserved_AddsHistoryOnce()
    {
        var harness = _factory.Services.GetTestHarness();
        var (id, code) = await PlaceGuestOrderAsync(2, 1);
        await BusWait.PublishedAsync<OrderPlaced>(harness, m => m.OrderId == id);

        var reserved = new StockReserved { OrderId = id, OrderCode = code, ReservedAt = DateTime.UtcNow };
        await harness.Bus.Publish(reserved);
        await harness.Bus.Publish(reserved with { ReservedAt = DateTime.UtcNow.AddSeconds(1) });
        await BusWait.ConsumedAsync<StockReserved>(harness, m => m.OrderId == id, count: 2);

        var order = await OrderAsAdminAsync(code);
        Assert.Equal("Pending", order.GetProperty("orderStatus").GetString());
        Assert.Single(order.GetProperty("histories").EnumerateArray(), h => h.GetProperty("status").GetString() == "Kho đã giữ hàng");
    }

    /// <summary>
    /// Inventory không đủ hàng → đơn tự hủy, ghi lý do, hoàn lượt dùng coupon; KHÔNG phát OrderCancelled (kho chưa giữ gì).
    /// </summary>
    [Fact]
    public async Task Saga_StockReservationFailed_CancelsOrderWithReason_RestoresCoupon()
    {
        var harness = _factory.Services.GetTestHarness();
        SetBearer(TestTokens.Admin());
        var couponsBefore = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/coupons")).Content.ReadAsStreamAsync()))
            .EnumerateArray().First(c => c.GetProperty("code").GetString() == "ICHIE2024").GetProperty("usedCount").GetInt32();

        var (id, code) = await PlaceGuestOrderAsync(1, 1, "ICHIE2024");
        await BusWait.PublishedAsync<OrderPlaced>(harness, m => m.OrderId == id);
        await harness.Bus.Publish(new StockReservationFailed
        {
            OrderId = id, OrderCode = code, Reason = "'Sản phẩm thử' không đủ tồn kho (còn 0).", FailedAt = DateTime.UtcNow
        });
        await BusWait.ConsumedAsync<StockReservationFailed>(harness, m => m.OrderId == id);

        var order = await OrderAsAdminAsync(code);
        Assert.Equal("Cancelled", order.GetProperty("orderStatus").GetString());
        Assert.Contains(order.GetProperty("histories").EnumerateArray(),
            h => (h.GetProperty("note").GetString() ?? "").Contains("Hết hàng — đơn tự hủy") && h.GetProperty("changedBy").GetString() == "Hệ thống (kho)");
        SetBearer(TestTokens.Admin());
        var couponsAfter = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/coupons")).Content.ReadAsStreamAsync()))
            .EnumerateArray().First(c => c.GetProperty("code").GetString() == "ICHIE2024").GetProperty("usedCount").GetInt32();
        Assert.Equal(couponsBefore, couponsAfter);
        Assert.DoesNotContain(harness.Published.Select<OrderCancelled>(), m => m.Context.Message.OrderId == id);
        SetBearer(null);
    }

    /// <summary>Admin hủy đơn → phát OrderCancelled để Inventory trả hàng đã giữ.</summary>
    [Fact]
    public async Task Saga_AdminCancels_PublishesOrderCancelled()
    {
        var harness = _factory.Services.GetTestHarness();
        var (id, code) = await PlaceGuestOrderAsync(2, 1);
        SetBearer(TestTokens.Admin());
        Assert.Equal(HttpStatusCode.OK,
            (await _client.PutAsJsonAsync($"/api/orders/{code}/status", new { status = "Cancelled", note = "Khách đổi ý" })).StatusCode);
        SetBearer(null);
        var cancelled = (await BusWait.PublishedAsync<OrderCancelled>(harness, m => m.OrderId == id)).Single();
        Assert.Equal(code, cancelled.OrderCode);
    }

    /// <summary>Bản sao tồn: ProductStockChanged mới hơn được áp (sản phẩm + biến thể); phiên bản cũ đến trễ bị bỏ qua.</summary>
    [Fact]
    public async Task StockReplica_AppliesNewerVersionOnly()
    {
        var harness = _factory.Services.GetTestHarness();
        await harness.Bus.Publish(new ProductStockChanged { ProductId = 7, Quantity = 42, Version = 1_000_000, ChangedAt = DateTime.UtcNow });
        await BusWait.ConsumedAsync<ProductStockChanged>(harness, m => m.ProductId == 7 && m.Version == 1_000_000);
        await harness.Bus.Publish(new ProductStockChanged { ProductId = 7, Quantity = 3, Version = 999_999, ChangedAt = DateTime.UtcNow });
        await BusWait.ConsumedAsync<ProductStockChanged>(harness, m => m.ProductId == 7 && m.Version == 999_999);

        Assert.Equal(42, (await ReplicaAsync(7))!.StockQuantity);
    }

    // ─────────────────────── microservice G4: bản sao danh mục từ Catalog ───────────────────────────

    private async Task<IchiEShop.Entity.Models.CatalogProduct?> ReplicaAsync(int productId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IchiEShop.Infrastructure.Persistence.IchiEShopDbContext>();
        return await db.CatalogProducts.IgnoreQueryFilters().AsNoTracking().Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == productId);
    }

    private static int _nextCatalogId = 900_000 + Random.Shared.Next(0, 50_000);

    /// <summary>Đóng vai Catalog service: phát ProductCatalogChanged cho sản phẩm mới, chờ Core nhận xong.</summary>
    private async Task<int> PublishCatalogProductAsync(int initialStock = 5, decimal price = 100_000m, DateTime? changedAt = null,
        int? productId = null, int sold = 0, decimal rating = 0m, int reviews = 0, bool deleted = false, params CatalogVariant[] variants)
    {
        var id = productId ?? Interlocked.Increment(ref _nextCatalogId);
        var harness = _factory.Services.GetTestHarness();
        var at = changedAt ?? DateTime.UtcNow;
        await harness.Bus.Publish(new ProductCatalogChanged
        {
            ProductId = id, Name = "IT Catalog " + id, Slug = "it-catalog-" + id, Sku = "IT-CAT-" + id, CategoryId = 4, Price = price,
            InitialStock = initialStock, SoldCount = sold, Rating = rating, ReviewCount = reviews, IsDeleted = deleted,
            Variants = variants.ToList(), ChangedAt = at
        });
        await BusWait.ConsumedAsync<ProductCatalogChanged>(harness, m => m.ProductId == id && m.ChangedAt == at);
        return id;
    }

    /// <summary>
    /// Sản phẩm mới từ Catalog: tạo bản sao với tồn ban đầu, lượt bán, điểm. Sự kiện sau chỉ cập nhật thông tin / giá / biến thể —
    /// GIỮ tồn (Inventory báo riêng) và lượt bán / điểm (Core tự quản). Sự kiện cũ đến trễ bị bỏ qua; xóa thì ẩn khỏi truy vấn.
    /// </summary>
    [Fact]
    public async Task CatalogReplica_UpsertKeepsStockAndStats_IgnoresStaleEvents_HidesDeleted()
    {
        var t0 = DateTime.UtcNow;
        var id = await PublishCatalogProductAsync(initialStock: 4, price: 200_000m, changedAt: t0, sold: 3, rating: 4.5m, reviews: 2,
            variants: new CatalogVariant { VariantId = Interlocked.Increment(ref _nextCatalogId), Label = "Std", Edition = "Std", InitialStock = 4, IsActive = true });
        var created = (await ReplicaAsync(id))!;
        Assert.Equal((200_000m, 4, 3, 4.5m, 2), (created.Price, created.StockQuantity, created.SoldCount, created.Rating, created.ReviewCount));
        var variantId = Assert.Single(created.Variants).Id;

        await PublishCatalogProductAsync(initialStock: 99, price: 180_000m, changedAt: t0.AddSeconds(5), productId: id,
            variants: new CatalogVariant { VariantId = variantId, Label = "Std", Edition = "Std", InitialStock = 99, IsActive = true });
        var updated = (await ReplicaAsync(id))!;
        Assert.Equal((180_000m, 4, 3, 4.5m), (updated.Price, updated.StockQuantity, updated.SoldCount, updated.Rating));
        Assert.Equal(4, updated.Variants.Single().StockQuantity);

        await PublishCatalogProductAsync(price: 1m, changedAt: t0.AddSeconds(1), productId: id);   // cũ hơn → bỏ qua
        Assert.Equal(180_000m, (await ReplicaAsync(id))!.Price);

        await PublishCatalogProductAsync(changedAt: t0.AddSeconds(10), productId: id, deleted: true);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IchiEShop.Infrastructure.Persistence.IchiEShopDbContext>();
        Assert.False(await db.CatalogProducts.AnyAsync(p => p.Id == id));            // bộ lọc ẩn sản phẩm đã xóa
        Assert.True((await ReplicaAsync(id))!.IsDeleted);
    }

    /// <summary>Đặt hàng dùng bản sao: sản phẩm Catalog vừa phát là đặt được ngay; sản phẩm đã xóa ở Catalog thì không.</summary>
    [Fact]
    public async Task Order_UsesReplica_NewProductOrderable_DeletedRejected()
    {
        var id = await PublishCatalogProductAsync(initialStock: 3, price: 120_000m);
        var (orderId, _) = await PlaceGuestOrderAsync(id, 1);
        var placed = (await BusWait.PublishedAsync<OrderPlaced>(_factory.Services.GetTestHarness(), m => m.OrderId == orderId)).Single();
        Assert.Equal(id, placed.Lines.Single().ProductId);

        await PublishCatalogProductAsync(changedAt: DateTime.UtcNow.AddSeconds(5), productId: id, deleted: true);
        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "IT", recipientPhone = "0909123456", shippingAddress = "1 Test Street", items = new[] { new { productId = id, quantity = 1 } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    /// <summary>Danh mục từ Catalog: thêm / đổi tên / xóa trên bản sao (dashboard tính tỉ trọng theo danh mục).</summary>
    [Fact]
    public async Task CatalogReplica_CategoryEvents()
    {
        var harness = _factory.Services.GetTestHarness();
        var id = Interlocked.Increment(ref _nextCatalogId);
        var t0 = DateTime.UtcNow;
        async Task SendAsync(CategoryCatalogChanged e)
        {
            await harness.Bus.Publish(e);
            await BusWait.ConsumedAsync<CategoryCatalogChanged>(harness, m => m.CategoryId == id && m.ChangedAt == e.ChangedAt);
        }
        async Task<IchiEShop.Entity.Models.CatalogCategory?> GetAsync()
        {
            using var scope = _factory.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IchiEShop.Infrastructure.Persistence.IchiEShopDbContext>()
                .CatalogCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        }

        await SendAsync(new CategoryCatalogChanged { CategoryId = id, Title = "IT Danh mục", Slug = "it-dm-" + id, Position = 9, IsActive = true, ChangedAt = t0 });
        Assert.Equal("IT Danh mục", (await GetAsync())!.Title);
        await SendAsync(new CategoryCatalogChanged { CategoryId = id, Title = "IT Đổi tên", Slug = "it-dm-" + id, Position = 9, IsActive = true, ChangedAt = t0.AddSeconds(1) });
        Assert.Equal("IT Đổi tên", (await GetAsync())!.Title);
        await SendAsync(new CategoryCatalogChanged { CategoryId = id, Title = "IT Đổi tên", Slug = "it-dm-" + id, IsDeleted = true, ChangedAt = t0.AddSeconds(2) });
        Assert.Null(await GetAsync());
    }

    /// <summary>Hàng cũ (Chợ 2nd đang bán) theo slug sản phẩm — công khai; MVC ghép vào trang chi tiết / giỏ hàng.</summary>
    [Fact]
    public async Task UsedOptions_PublicBySlug_OnlySellingItems()
    {
        SetBearer(null);
        var resp = await _client.GetAsync("/api/consignment/used-options?slug=blockcross-bcg-009-wing-gundam-zero");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var items = GetData(await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync())).EnumerateArray().ToList();
        Assert.NotEmpty(items);
        Assert.All(items, i => Assert.True(i.GetProperty("price").GetDecimal() > 0));

        var none = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/consignment/used-options?slug=khong-co")).Content.ReadAsStreamAsync()));
        Assert.Equal(0, none.GetArrayLength());
    }

    /// <summary>Hủy đơn: Core trừ lượt bán trên bản sao và báo Catalog (ProductSalesChanged với số âm).</summary>
    [Fact]
    public async Task CancelOrder_PublishesNegativeSales()
    {
        var id = await PublishCatalogProductAsync(initialStock: 5, sold: 2);
        var (orderId, code) = await PlaceGuestOrderAsync(id, 2);
        Assert.Equal(4, (await ReplicaAsync(id))!.SoldCount);
        SetBearer(TestTokens.Admin());
        Assert.Equal(HttpStatusCode.OK,
            (await _client.PutAsJsonAsync($"/api/orders/{code}/status", new { status = "Cancelled", note = "IT" })).StatusCode);
        SetBearer(null);

        var harness = _factory.Services.GetTestHarness();
        var sales = await BusWait.PublishedAsync<ProductSalesChanged>(harness, m => m.OrderId == orderId, count: 2);
        Assert.Contains(sales, m => m.Items.Single().QuantityDelta == -2);
        Assert.Equal(2, (await ReplicaAsync(id))!.SoldCount);
    }

    /// <summary>Trợ lý AI trên SQL Server thật: 25 câu gửi cùng lúc từ một khách vẫn chỉ 10 câu được trả lời.</summary>
    [Fact]
    public async Task Assistant_TenQuestionsPerGuestPerDay_EvenInParallel()
    {
        SetBearer(null);
        async Task<JsonElement> PostAsync(string action, object body)
        {
            var resp = await _client.PostAsJsonAsync("/api/assistant/" + action, body);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            return GetData(await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync()));
        }

        var answers = await Task.WhenAll(Enumerable.Range(0, 25).Select(i => PostAsync("ask", new { question = "Câu " + i, clientIp = "198.51.100.1", adultConfirmed = true })));
        var outcomes = answers.Select(a => a.GetProperty("outcome").GetString()).ToList();
        Assert.Equal((10, 15), (outcomes.Count(o => o == "Answered"), outcomes.Count(o => o == "VisitorLimit")));
        var product = answers.First(a => a.GetProperty("outcome").GetString() == "Answered").GetProperty("products")[0];
        Assert.Equal(5, product.GetProperty("id").GetInt32());
        Assert.True(product.GetProperty("price").GetDecimal() > 0);

        Assert.Equal(0, (await PostAsync("status", new { clientIp = "198.51.100.1" })).GetProperty("remaining").GetInt32());
        Assert.Equal(10, (await PostAsync("status", new { clientIp = "198.51.100.2" })).GetProperty("remaining").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/assistant/ask", new { question = "", clientIp = "198.51.100.2", adultConfirmed = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/assistant/ask", new { question = "Câu 1", clientIp = "198.51.100.2" })).StatusCode);
    }

    [Fact]
    public async Task AssistantQuota_ShopCap_ReturnsTurns_AndClearsOldDays()
    {
        using var scope = _factory.Services.CreateScope();
        var quota = scope.ServiceProvider.GetRequiredService<IchiEShop.Application.Interfaces.Services.IAssistantQuota>();
        var db = scope.ServiceProvider.GetRequiredService<IchiEShopDbContext>();
        var day = new DateOnly(2099, 1, 1);   // ngày riêng, không đụng các test khác

        Assert.Equal("Taken", (await quota.TakeAsync(day, "u:a", 10, 2)).ToString());
        Assert.Equal("Taken", (await quota.TakeAsync(day, "u:b", 10, 2)).ToString());
        Assert.Equal("ShopLimit", (await quota.TakeAsync(day, "u:a", 10, 2)).ToString());
        Assert.Equal(1, await quota.UsedAsync(day, "u:a"));   // shop hết lượt thì khách không bị trừ

        await quota.ReturnAsync(day, "u:a");
        Assert.Equal((0, 1), (await quota.UsedAsync(day, "u:a"), await quota.UsedAsync(day, "shop")));
        Assert.Equal("Taken", (await quota.TakeAsync(day, "u:b", 10, 2)).ToString());

        var later = day.AddDays(30);
        await quota.TakeAsync(later, "u:a", 10, 2);
        Assert.False(await db.AssistantUsages.AnyAsync(x => x.Day == day));
        await db.AssistantUsages.Where(x => x.Day == later).ExecuteDeleteAsync();
    }

    /// <summary>Câu chữ mẫu của trang chính sách được làm mới khi khởi động, trừ trang admin đã tự sửa.</summary>
    [Fact]
    public async Task SamplePages_AreRefreshedOnStartup_UnlessAdminEditedThem()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IchiEShopDbContext>();
        var untouched = await db.StaticPages.SingleAsync(p => p.Slug == "chinh-sach-bao-mat");
        var edited = await db.StaticPages.SingleAsync(p => p.Slug == "dieu-khoan-dich-vu");
        var (sample, original, author) = (untouched.Content, edited.Content, edited.UpdatedBy);
        Assert.Contains("Gemini của Google", sample);
        (untouched.Content, edited.Content, edited.UpdatedBy) = ("Bản cũ", "Admin tự viết", "admin");
        await db.SaveChangesAsync();

        await IchiEShop.Infrastructure.Seed.DbInitializer.SeedAsync(_factory.Services);

        db.ChangeTracker.Clear();
        Assert.Equal(sample, (await db.StaticPages.SingleAsync(p => p.Slug == "chinh-sach-bao-mat")).Content);
        edited = await db.StaticPages.SingleAsync(p => p.Slug == "dieu-khoan-dich-vu");
        Assert.Equal("Admin tự viết", edited.Content);
        (edited.Content, edited.UpdatedBy) = (original, author);
        await db.SaveChangesAsync();
    }

    // ─────────────────────── Chốt chặn luồng đặt hàng (chạy trên SQL Server thật) ───────────────────────────

    /// <summary>Bấm "Đặt hàng" nhiều lần: các yêu cầu cùng mã đến song song → đúng một đơn, ai cũng nhận về đơn đó.</summary>
    [Fact]
    public async Task CreateOrder_SameRequestIdInParallel_OneOrder()
    {
        SetBearer(null);
        var requestId = Guid.NewGuid().ToString("N");
        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "IT bam hai lan", recipientPhone = "0909123456", shippingAddress = "1 Test Street", requestId,
            couponCode = "ICHIE2024", items = new[] { new { productId = 2, quantity = 1 } }
        })));

        var codes = new HashSet<string>();
        foreach (var r in responses)
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            codes.Add(GetData(await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).GetProperty("orderCode").GetString()!);
        }
        Assert.Single(codes);
        using var scope = _factory.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<IchiEShopDbContext>()
            .Set<IchiEShop.Entity.Models.Order>().CountAsync(o => o.RequestId == requestId));
    }

    /// <summary>Ghi chú dài hết mức form cho nhập vẫn lưu được (cột từng chỉ chứa 255 ký tự → lỗi 500); quá mức → 400.</summary>
    [Fact]
    public async Task OrderNotes_LongestAllowed_AreSaved()
    {
        var (_, code) = await PlaceGuestOrderAsync(2, 1);
        var note = new string('g', 300);
        SetBearer(TestTokens.Admin());
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync($"/api/orders/{code}/status", new { status = "Confirmed", note = note + "g" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/orders/{code}/status", new { status = "Confirmed", note })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/orders/{code}/payment", new { note })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/orders/{code}/status", new { status = "Cancelled", note })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/orders/{code}/refund", new { note })).StatusCode);
        SetBearer(null);
        var order = await OrderAsAdminAsync(code);
        Assert.Equal(4, order.GetProperty("histories").EnumerateArray().Count(h => h.GetProperty("note").GetString() == note));
    }

    /// <summary>
    /// Cổng báo tiền về đúng lúc đơn đang bị sửa (admin đổi trạng thái, kho báo giữ hàng): kết quả thanh toán không được mất.
    /// Trước đây bên ghi sau bị xung đột RowVersion, Core trả mã 02 "đã xử lý" trong khi đơn vẫn chưa thanh toán.
    /// </summary>
    [Fact]
    public async Task VnPay_IpnWhileOrderIsBeingEdited_PaymentIsNeverLost()
    {
        var harness = _factory.Services.GetTestHarness();
        for (var round = 0; round < 12; round++)
        {
            SetBearer(null);
            const string phone = "0909555777";
            var placed = await _client.PostAsJsonAsync("/api/orders", new
            {
                recipientName = "IT tranh chap", recipientPhone = phone, shippingAddress = "1 Test Street",
                paymentMethod = "VNPAY", items = new[] { new { productId = 2, quantity = 1 } }
            });
            var order = GetData(await JsonDocument.ParseAsync(await placed.Content.ReadAsStreamAsync()));
            var (id, code) = (order.GetProperty("id").GetInt32(), order.GetProperty("orderCode").GetString()!);
            var pay = GetData(await JsonDocument.ParseAsync(await (await _client.PostAsJsonAsync($"/api/payments/vnpay/{code}", new { phone })).Content.ReadAsStreamAsync()));
            var data = IchiEShop.Application.Common.VnPaySigner.BuildData(new Dictionary<string, string?>
            {
                ["vnp_Amount"] = ((long)order.GetProperty("grandTotal").GetDecimal() * 100).ToString(), ["vnp_ResponseCode"] = "00",
                ["vnp_TmnCode"] = ApiTestFactory.VnPayTmnCode, ["vnp_TransactionNo"] = "1422" + round, ["vnp_TransactionStatus"] = "00",
                ["vnp_TxnRef"] = pay.GetProperty("txnRef").GetString(),
            });
            var ipnUrl = "/api/payments/vnpay/ipn?" + data + "&vnp_SecureHash="
                         + IchiEShop.Application.Common.VnPaySigner.HmacSha512(ApiTestFactory.VnPaySecret, data);

            using var admin = new HttpRequestMessage(HttpMethod.Put, $"/api/orders/{code}/status") { Content = JsonContent.Create(new { status = "Confirmed" }) };
            admin.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.Admin());
            var ipns = new[] { _client.GetAsync(ipnUrl), _client.GetAsync(ipnUrl) };
            var edit = _client.SendAsync(admin);
            var reserved = harness.Bus.Publish(new StockReserved { OrderId = id, OrderCode = code, ReservedAt = DateTime.UtcNow });
            await Task.WhenAll([.. ipns, edit, reserved]);

            var answers = new List<string>();
            foreach (var ipn in ipns) answers.Add((await JsonDocument.ParseAsync(await (await ipn).Content.ReadAsStreamAsync())).RootElement.GetProperty("RspCode").GetString()!);
            Assert.Equal(["00", "02"], answers.Order());
            Assert.Contains((await edit).StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Conflict });   // người sửa tay bấm lại được, cổng thì không

            var after = await OrderAsAdminAsync(code);
            Assert.Equal("Paid", after.GetProperty("paymentStatus").GetString());
            Assert.Single(after.GetProperty("histories").EnumerateArray(), h => h.GetProperty("changedBy").GetString() == "Cổng VNPay");
        }
    }

    /// <summary>Tác vụ nền hủy đơn trả trước quá hạn trên SQL Server: đúng đơn quá hạn, trả kho, báo khách; đơn mới còn nguyên.</summary>
    [Fact]
    public async Task UnpaidOrderWorker_CancelsExpiredOnly()
    {
        var harness = _factory.Services.GetTestHarness();
        async Task<(int Id, string Code)> PlaceVnPayAsync()
        {
            SetBearer(null);
            var resp = await _client.PostAsJsonAsync("/api/orders", new
            {
                recipientName = "IT qua han", recipientPhone = "0909123456", shippingAddress = "1 Test Street", paymentMethod = "VNPAY",
                recipientEmail = "quahan@ichie.test", items = new[] { new { productId = 2, quantity = 1 } }
            });
            var data = GetData(await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync()));
            return (data.GetProperty("id").GetInt32(), data.GetProperty("orderCode").GetString()!);
        }
        var old = await PlaceVnPayAsync();
        var fresh = await PlaceVnPayAsync();
        using (var scope = _factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<IchiEShopDbContext>().Database
                .ExecuteSqlAsync($"UPDATE Orders SET CreatedAt = DATEADD(hour, -25, CreatedAt) WHERE Id = {old.Id}");

        var worker = _factory.Services.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<IchiEShop.Services.Services.UnpaidOrderWorker>().Single();
        Assert.Equal(1, await worker.SweepAsync());
        Assert.Equal(0, await worker.SweepAsync());

        Assert.Equal("Cancelled", (await OrderAsAdminAsync(old.Code)).GetProperty("orderStatus").GetString());
        Assert.Equal("Pending", (await OrderAsAdminAsync(fresh.Code)).GetProperty("orderStatus").GetString());
        await BusWait.PublishedAsync<OrderCancelled>(harness, m => m.OrderId == old.Id);
        await BusWait.ConsumedAsync<OrderMailRequested>(harness, m => m.OrderId == old.Id && m.CancelReason == OrderMailRequested.Unpaid);
        Assert.Contains(_factory.Mail.Full, m => m.Subject.Contains(old.Code) && m.Subject.Contains("đã được hủy"));
    }
}
