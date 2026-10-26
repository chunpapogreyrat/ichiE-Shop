using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Integration;

/// <summary>
/// All integration tests in one class so xUnit runs them sequentially
/// (single test runner instance → no DB race conditions).
/// </summary>
[Collection("Integration")]
public class ApiIntegrationTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly CapturingMailSender _mail;

    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ApiIntegrationTests(ApiTestFactory factory)
    {
        _mail = factory.Mail;
        _client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    // ─────────────────────── helpers ───────────────────────────

    private async Task<string> LoginAsync(string user, string pass)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new { userName = user, password = pass });
        resp.EnsureSuccessStatusCode();
        var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
        return doc.RootElement.GetProperty("data").GetProperty("token").GetString()!;
    }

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

    /// <summary>a) GET /api/products → 200, envelope success=true, ≥40 items seeded.</summary>
    [Fact]
    public async Task Products_Get_ReturnsEnvelopeWithItems()
    {
        SetBearer(null);
        var resp = await _client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
        Assert.True(GetSuccess(doc));

        var data = GetData(doc);
        Assert.True(data.GetProperty("totalItems").GetInt32() >= 40);
        Assert.NotEmpty(data.GetProperty("items").EnumerateArray());
    }

    /// <summary>b) GET /api/products/1 → 200 id==1; /api/products/999999 → 404.</summary>
    [Fact]
    public async Task ProductDetail_Existing_Returns200_Missing_Returns404()
    {
        SetBearer(null);

        var ok = await _client.GetAsync("/api/products/1");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var doc = await JsonDocument.ParseAsync(await ok.Content.ReadAsStreamAsync());
        Assert.Equal(1, GetData(doc).GetProperty("id").GetInt32());

        var notFound = await _client.GetAsync("/api/products/999999");
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
    }

    /// <summary>c) POST /api/products without token → 401.</summary>
    [Fact]
    public async Task CreateProduct_NoToken_401()
    {
        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("ntoken"));
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    /// <summary>d) Customer token → POST /api/products → 403.</summary>
    [Fact]
    public async Task CreateProduct_CustomerToken_403()
    {
        SetBearer(await LoginAsync("khach", "Khach@123"));
        var resp = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("cust"));
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        SetBearer(null);
    }

    /// <summary>e) Admin token → create product → 201, then GET by id → 200.</summary>
    [Fact]
    public async Task CreateProduct_AdminToken_201_AndRetrievable()
    {
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var body = BuildValidProduct("it");
        var resp = await _client.PostAsJsonAsync("/api/products", body);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
        var id = GetData(doc).GetProperty("id").GetInt32();
        Assert.True(id > 0);

        SetBearer(null);
        var getResp = await _client.GetAsync($"/api/products/{id}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
    }

    /// <summary>f) Admin token, missing Name → 400, success=false, errors has "Name".</summary>
    [Fact]
    public async Task CreateProduct_MissingName_400WithErrors()
    {
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var body = new
        {
            // Name intentionally omitted
            slug = $"slug-{Guid.NewGuid():N}",
            sKU = $"SKU-{Guid.NewGuid():N}"[..20],
            categoryId = 4,
            price = 100_000,
            stockQuantity = 5
        };
        var resp = await _client.PostAsJsonAsync("/api/products", body);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
        Assert.False(GetSuccess(doc));

        // errors object must contain a "Name" key
        var errors = doc.RootElement.GetProperty("errors");
        Assert.True(
            errors.TryGetProperty("Name", out _) || errors.TryGetProperty("name", out _),
            "Expected validation error for 'Name'");

        SetBearer(null);
    }

    /// <summary>g) Wrong password → not 200 (400 or 401).</summary>
    [Fact]
    public async Task Login_WrongPassword_Returns400or401()
    {
        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/auth/login",
            new { userName = "admin", password = "WRONG_PASS_XYZ" });
        Assert.NotEqual(HttpStatusCode.OK, resp.StatusCode);
    }

    /// <summary>
    /// h) Place order for product #2:
    ///    – GrandTotal == unitPrice×2 + shippingFee
    ///    – StockQuantity decremented by 2.
    /// </summary>
    [Fact]
    public async Task CreateOrder_Public_ComputesGrandTotal()
    {
        SetBearer(null);

        // Fetch product #2 price & stock before ordering
        var beforeResp = await _client.GetAsync("/api/products/2");
        Assert.Equal(HttpStatusCode.OK, beforeResp.StatusCode);
        var beforeDoc = await JsonDocument.ParseAsync(await beforeResp.Content.ReadAsStreamAsync());
        var beforeData = GetData(beforeDoc);
        var unitPrice = beforeData.GetProperty("price").GetDecimal();
        // Use SalePrice if available
        if (beforeData.TryGetProperty("salePrice", out var spElem) && spElem.ValueKind != JsonValueKind.Null)
            unitPrice = spElem.GetDecimal();
        var stockBefore = beforeData.GetProperty("stockQuantity").GetInt32();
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

        // Verify stock decremented
        var afterResp = await _client.GetAsync("/api/products/2");
        var afterDoc = await JsonDocument.ParseAsync(await afterResp.Content.ReadAsStreamAsync());
        var stockAfter = GetData(afterDoc).GetProperty("stockQuantity").GetInt32();
        Assert.Equal(stockBefore - qty, stockAfter);
    }

    /// <summary>
    /// Sprint B3 (vá R5): chọn "Giao hàng hỏa tốc" phải bị tính phí 55.000đ dù đơn đủ điều kiện miễn ship
    /// tiêu chuẩn (≥500.000đ) — trước đây server luôn tính như giao hàng tiêu chuẩn, bỏ qua lựa chọn của khách.
    /// </summary>
    [Fact]
    public async Task CreateOrder_ExpressShipping_ChargesFullFee_EvenOnLargeOrder()
    {
        SetBearer(null);
        var beforeResp = await _client.GetAsync("/api/products/3");
        var beforeData = GetData(await JsonDocument.ParseAsync(await beforeResp.Content.ReadAsStreamAsync()));
        var unitPrice = beforeData.TryGetProperty("salePrice", out var sp) && sp.ValueKind != JsonValueKind.Null
            ? sp.GetDecimal() : beforeData.GetProperty("price").GetDecimal();
        var stockBefore = beforeData.GetProperty("stockQuantity").GetInt32();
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
        SetBearer(await LoginAsync("admin", "Admin@123"));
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

        SetBearer(await LoginAsync("admin", "Admin@123"));
        var auth = await _client.GetAsync("/api/coupons");
        Assert.Equal(HttpStatusCode.OK, auth.StatusCode);
        SetBearer(null);
    }

    /// <summary>k) Categories: đọc công khai; ghi cần Admin/Staff; xóa danh mục có sản phẩm → 400.</summary>
    [Fact]
    public async Task Categories_ReadPublic_WriteNeedsStaff_DeleteWithProducts400()
    {
        SetBearer(null);
        var pub = await _client.GetAsync("/api/categories");
        Assert.Equal(HttpStatusCode.OK, pub.StatusCode);
        var pubDoc = await JsonDocument.ParseAsync(await pub.Content.ReadAsStreamAsync());
        Assert.Contains(GetData(pubDoc).EnumerateArray(), c => c.GetProperty("productCount").GetInt32() > 0);

        var body = new { title = "IT Cat", slug = "it-cat-" + Guid.NewGuid().ToString("N")[..6], position = 9, isActive = true };
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsJsonAsync("/api/categories", body)).StatusCode);

        SetBearer(await LoginAsync("khach", "Khach@123"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PostAsJsonAsync("/api/categories", body)).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        var created = await _client.PostAsJsonAsync("/api/categories", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/categories/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.DeleteAsync("/api/categories/4")).StatusCode);
        SetBearer(null);
    }

    /// <summary>l) Suppliers: trạng thái không hợp lệ → 400; tạo/sửa/xóa hợp lệ.</summary>
    [Fact]
    public async Task Suppliers_Crud_AsAdmin_InvalidStatus400()
    {
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var name = "IT Supplier " + Guid.NewGuid().ToString("N")[..6];

        var bad = await _client.PostAsJsonAsync("/api/suppliers", new { name, status = "Nope" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var created = await _client.PostAsJsonAsync("/api/suppliers", new { name, status = "Pre-order", country = "Nhật Bản" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        var upd = await _client.PutAsJsonAsync($"/api/suppliers/{id}", new { name, status = "Tạm dừng" });
        Assert.Equal(HttpStatusCode.OK, upd.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/suppliers/{id}")).StatusCode);
        SetBearer(null);
    }

    /// <summary>m) Users: chỉ Admin; tạo → đăng nhập được; khóa → không đăng nhập được; không tự khóa mình.</summary>
    [Fact]
    public async Task Users_AdminOnly_CreateLockAndSelfGuard()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/users")).StatusCode);
        SetBearer(await LoginAsync("khach", "Khach@123"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/users")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        var list = await _client.GetAsync("/api/users?search=admin");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var listDoc = await JsonDocument.ParseAsync(await list.Content.ReadAsStreamAsync());
        var adminRow = GetData(listDoc).GetProperty("items").EnumerateArray().First(u => u.GetProperty("userName").GetString() == "admin");
        Assert.Equal("Admin", adminRow.GetProperty("role").GetString());
        var adminId = adminRow.GetProperty("id").GetString()!;

        // tự khóa mình → 400
        var selfLock = await _client.PutAsJsonAsync($"/api/users/{adminId}", new { fullName = "Admin", role = "Admin", status = "Locked" });
        Assert.Equal(HttpStatusCode.BadRequest, selfLock.StatusCode);
        // tự hạ quyền → 400
        var selfDemote = await _client.PutAsJsonAsync($"/api/users/{adminId}", new { fullName = "Admin", role = "Staff", status = "Active" });
        Assert.Equal(HttpStatusCode.BadRequest, selfDemote.StatusCode);

        var email = $"it-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        var badRole = await _client.PostAsJsonAsync("/api/users", new { fullName = "IT", email, password = "Test@1234", role = "Root" });
        Assert.Equal(HttpStatusCode.BadRequest, badRole.StatusCode);
        var weak = await _client.PostAsJsonAsync("/api/users", new { fullName = "IT", email, password = "1", role = "Staff" });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);

        var created = await _client.PostAsJsonAsync("/api/users", new { fullName = "IT User", email, password = "Test@1234", role = "Staff" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var newId = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetString()!;
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/users", new { fullName = "Dup", email, password = "Test@1234", role = "Staff" })).StatusCode);

        // đăng nhập được, rồi khóa → bị từ chối
        SetBearer(null);
        await LoginAsync(email, "Test@1234");
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var locked = await _client.PutAsJsonAsync($"/api/users/{newId}", new { fullName = "IT User", role = "Customer", status = "Locked" });
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        var lockedDoc = await JsonDocument.ParseAsync(await locked.Content.ReadAsStreamAsync());
        Assert.Equal("Customer", GetData(lockedDoc).GetProperty("role").GetString());
        Assert.Equal("Locked", GetData(lockedDoc).GetProperty("status").GetString());

        SetBearer(null);
        var denied = await _client.PostAsJsonAsync("/api/auth/login", new { userName = email, password = "Test@1234" });
        Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
    }

    /// <summary>n) Revenue: chỉ Admin; trả về đủ số tháng liên tục.</summary>
    [Fact]
    public async Task Revenue_AdminOnly_ReturnsContinuousMonths()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/revenue")).StatusCode);
        SetBearer(await LoginAsync("khach", "Khach@123"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/revenue")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        var resp = await _client.GetAsync("/api/revenue?months=6");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var data = GetData(await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync()));
        Assert.Equal(6, data.GetProperty("months").GetArrayLength());
        Assert.True(data.GetProperty("totalRevenue").GetDecimal() >= 0);
        SetBearer(null);
    }

    /// <summary>Sprint C3 (R6, R13): khóa tài khoản / đổi mật khẩu / đổi vai trò làm token đang dùng hết hiệu lực ngay.</summary>
    [Fact]
    public async Task Sessions_LockedOrPasswordChangedOrRoleChanged_OldTokenRejected()
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var userName = "c3" + uid;
        SetBearer(null);
        var reg = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "C3 Test", userName, email = $"{userName}@test.local", password = "Test@1234"
        });
        Assert.True(reg.IsSuccessStatusCode, await reg.Content.ReadAsStringAsync());
        var token = await LoginAsync(userName, "Test@1234");

        SetBearer(token);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/orders/mine")).StatusCode);

        // Admin khóa → token cũ bị từ chối ngay; mở khóa → dùng lại được (stamp không đổi).
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var list = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/users?search={userName}")).Content.ReadAsStreamAsync()));
        var id = list.GetProperty("items").EnumerateArray().First().GetProperty("id").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/users/{id}", new { fullName = "C3 Test", role = "Customer", status = "Locked" })).StatusCode);
        SetBearer(token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/orders/mine")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/users/{id}", new { fullName = "C3 Test", role = "Customer", status = "Active" })).StatusCode);
        SetBearer(token);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/orders/mine")).StatusCode);

        // Đổi mật khẩu → token cũ hết hiệu lực, token mới trả về dùng được.
        var changed = await _client.PostAsJsonAsync("/api/auth/change-password", new { currentPassword = "Test@1234", newPassword = "Test@5678" });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var newToken = GetData(await JsonDocument.ParseAsync(await changed.Content.ReadAsStreamAsync())).GetProperty("token").GetString()!;
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/orders/mine")).StatusCode);
        SetBearer(newToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/orders/mine")).StatusCode);

        // Đổi vai trò (lên Staff) → token mang vai trò cũ bị từ chối, buộc đăng nhập lại để nhận vai trò mới.
        SetBearer(await LoginAsync("admin", "Admin@123"));
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/users/{id}", new { fullName = "C3 Test", role = "Staff", status = "Active" })).StatusCode);
        SetBearer(newToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/orders/mine")).StatusCode);
        SetBearer(null);
    }

    /// <summary>Sprint B6 (R7, R8): chỉ Admin/Staff xác nhận thanh toán; lịch sử ghi đúng người thao tác lấy từ token.</summary>
    [Fact]
    public async Task Orders_ConfirmPayment_AdminOnly_RecordsActorFromToken()
    {
        SetBearer(await LoginAsync("khach", "Khach@123"));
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

        SetBearer(await LoginAsync("admin", "Admin@123"));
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
        SetBearer(null);
    }

    /// <summary>o) Khách tự hủy đơn của mình: 401 khi chưa đăng nhập, 404 với đơn người khác, 200 rồi 400 khi hủy lại.</summary>
    [Fact]
    public async Task Orders_CustomerCancel_OwnPendingOnly()
    {
        SetBearer(await LoginAsync("khach", "Khach@123"));      // đơn được gắn với khách theo TOKEN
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

        SetBearer(await LoginAsync("admin", "Admin@123"));      // admin không phải chủ đơn → 404, không lộ sự tồn tại
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync($"/api/orders/{code}/cancel", new { })).StatusCode);

        SetBearer(await LoginAsync("khach", "Khach@123"));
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
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var users = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/users?search=khach")).Content.ReadAsStreamAsync());
        var khachId = GetData(users).GetProperty("items").EnumerateArray()
            .First(u => u.GetProperty("userName").GetString() == "khach").GetProperty("id").GetString();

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
        SetBearer(await LoginAsync("khach", "Khach@123"));
        var mine = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/orders/mine")).Content.ReadAsStreamAsync());
        Assert.DoesNotContain(GetData(mine).EnumerateArray(), o => o.GetProperty("orderCode").GetString() == code);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/orders/{code}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync($"/api/orders/{code}/cancel", new { })).StatusCode);

        // 4) Staff/Admin xem được mọi đơn; đơn seed của khách: chủ đơn xem được, người lạ thì không.
        SetBearer(await LoginAsync("admin", "Admin@123"));
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/orders/{code}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/orders/NOPE-000")).StatusCode);

        SetBearer(await LoginAsync("khach", "Khach@123"));
        var own = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/orders/mine")).Content.ReadAsStreamAsync());
        var ownCode = GetData(own).EnumerateArray().First().GetProperty("orderCode").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/orders/{ownCode}")).StatusCode);

        var email = $"other-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        var reg = await _client.PostAsJsonAsync("/api/auth/register", new { userName = email, email, fullName = "Nguoi La", password = "Test@1234" });
        Assert.Equal(HttpStatusCode.OK, reg.StatusCode);
        SetBearer(await LoginAsync(email, "Test@1234"));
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

        SetBearer(await LoginAsync("khach", "Khach@123"));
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

        SetBearer(await LoginAsync("khach", "Khach@123"));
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
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var adminAddrs = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/addresses")).Content.ReadAsStreamAsync());
        Assert.Empty(GetData(adminAddrs).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"/api/addresses/{addrId}")).StatusCode);
        var adminIds = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/wishlist/ids")).Content.ReadAsStreamAsync());
        Assert.Empty(GetData(adminIds).EnumerateArray());

        // Dọn dẹp bằng chính khách.
        SetBearer(await LoginAsync("khach", "Khach@123"));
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
        SetBearer(await LoginAsync("khach", "Khach@123"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/dashboard/notifications")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        var adminResp = await _client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.OK, adminResp.StatusCode);
        var adminData = GetData(await JsonDocument.ParseAsync(await adminResp.Content.ReadAsStreamAsync()));
        Assert.NotEqual(JsonValueKind.Null, adminData.GetProperty("revenueThisMonth").ValueKind);
        Assert.True(adminData.GetProperty("productsInStock").GetInt32() > 0);
        Assert.True(adminData.GetProperty("customers").GetInt32() >= 1);
        Assert.NotEmpty(adminData.GetProperty("categoryShares").EnumerateArray());

        var email = $"staff-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        var created = await _client.PostAsJsonAsync("/api/users", new { fullName = "Staff IT", email, password = "Test@1234", role = "Staff" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        SetBearer(await LoginAsync(email, "Test@1234"));
        var staffResp = await _client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.OK, staffResp.StatusCode);
        var staffData = GetData(await JsonDocument.ParseAsync(await staffResp.Content.ReadAsStreamAsync()));
        Assert.Equal(JsonValueKind.Null, staffData.GetProperty("revenueThisMonth").ValueKind);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/dashboard/notifications")).StatusCode);
        SetBearer(null);
    }

    /// <summary>
    /// Quên mật khẩu (B1): email lạ và email thật đều nhận 200 (không dò được tài khoản) nhưng chỉ email thật có thư;
    /// đặt lại bằng liên kết trong thư → mật khẩu mới đăng nhập được, mật khẩu cũ hỏng, liên kết dùng lần hai bị từ chối.
    /// </summary>
    [Fact]
    public async Task ForgotPassword_EndToEnd_ResetsPasswordOnce()
    {
        SetBearer(null);
        var email = $"forgot-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        var register = await _client.PostAsJsonAsync("/api/auth/register", new { fullName = "Forgot IT", userName = email, email, password = "Old@1234" });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var stranger = $"nobody-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        var unknownResp = await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email = stranger });
        Assert.Equal(HttpStatusCode.OK, unknownResp.StatusCode);
        Assert.Null(_mail.LastLinkTo(stranger));

        var knownResp = await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.OK, knownResp.StatusCode);
        var link = _mail.LastLinkTo(email);
        Assert.NotNull(link);
        var (linkEmail, token) = CapturingMailSender.ParseLink(link!);
        Assert.Equal(email, linkEmail);

        // mật khẩu yếu bị từ chối nhưng không "đốt" liên kết
        var weak = await _client.PostAsJsonAsync("/api/auth/reset-password", new { email, token, newPassword = "abcdef" });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);

        var reset = await _client.PostAsJsonAsync("/api/auth/reset-password", new { email, token, newPassword = "New@5678" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        Assert.False(string.IsNullOrEmpty(await LoginAsync(email, "New@5678")));
        var oldLogin = await _client.PostAsJsonAsync("/api/auth/login", new { userName = email, password = "Old@1234" });
        Assert.Equal(HttpStatusCode.BadRequest, oldLogin.StatusCode);

        var again = await _client.PostAsJsonAsync("/api/auth/reset-password", new { email, token, newPassword = "Third@9999" });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_MalformedEmail_Returns400()
    {
        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "khong-phai-email" });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_WithGarbageToken_Returns400_AndKeepsOldPassword()
    {
        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/auth/reset-password", new { email = "khach@ichie.vn", token = "khong-hop-le", newPassword = "Hacked@123" });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.False(string.IsNullOrEmpty(await LoginAsync("khach", "Khach@123")));
    }

    /// <summary>Lỗi chính sách mật khẩu của Identity trả về bằng tiếng Việt (đăng ký với mật khẩu quá đơn giản).</summary>
    [Fact]
    public async Task Register_WeakPassword_ReturnsVietnameseMessage()
    {
        SetBearer(null);
        var email = $"weak-{Guid.NewGuid().ToString("N")[..6]}@ichie.test";
        var resp = await _client.PostAsJsonAsync("/api/auth/register", new { fullName = "Weak IT", userName = email, email, password = "abcdef" });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var message = (await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync())).RootElement.GetProperty("message").GetString()!;
        Assert.Contains("Mật khẩu phải", message);
        Assert.DoesNotContain("Passwords must", message);
    }

    /// <summary>
    /// Sprint B2 (vá R10): bộ lọc thương hiệu/series/trạng thái/grade/scale/khoảng giá và sắp xếp theo đánh giá
    /// giờ chạy thật trên server. Đối chiếu với một lần gọi KHÔNG lọc (pageSize=100, gần như toàn bộ danh mục)
    /// để không phải hardcode số lượng theo dữ liệu seed cụ thể.
    /// </summary>
    [Fact]
    public async Task Products_ServerSideFilters_MatchClientSideComputationOnFullCatalog()
    {
        SetBearer(null);
        var allDoc = await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/products?pageSize=100")).Content.ReadAsStreamAsync());
        var all = GetData(allDoc).GetProperty("items").EnumerateArray().ToList();
        Assert.True(all.Count >= 40);

        int Prop(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : -1;
        string? Str(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        decimal Dec(JsonElement e, string name) => e.GetProperty(name).GetDecimal();

        // brandId — chọn thương hiệu có ít nhất 2 sản phẩm để phép lọc thật sự thu hẹp kết quả.
        var brandGroup = all.GroupBy(p => Prop(p, "brandId")).Where(g => g.Key >= 0 && g.Count() >= 2).First();
        var byBrand = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/products?brandId={brandGroup.Key}&pageSize=100")).Content.ReadAsStreamAsync()));
        Assert.Equal(brandGroup.Count(), byBrand.GetProperty("totalItems").GetInt32());
        Assert.All(byBrand.GetProperty("items").EnumerateArray(), i => Assert.Equal(brandGroup.Key, Prop(i, "brandId")));

        // seriesId
        var seriesGroup = all.GroupBy(p => Prop(p, "seriesId")).Where(g => g.Key >= 0 && g.Count() >= 2).First();
        var bySeries = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/products?seriesId={seriesGroup.Key}&pageSize=100")).Content.ReadAsStreamAsync()));
        Assert.Equal(seriesGroup.Count(), bySeries.GetProperty("totalItems").GetInt32());
        Assert.All(bySeries.GetProperty("items").EnumerateArray(), i => Assert.Equal(seriesGroup.Key, Prop(i, "seriesId")));

        // status
        var statusGroup = all.GroupBy(p => Str(p, "productStatus")!).First(g => g.Count() >= 1);
        var byStatus = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/products?status={statusGroup.Key}&pageSize=100")).Content.ReadAsStreamAsync()));
        Assert.Equal(statusGroup.Count(), byStatus.GetProperty("totalItems").GetInt32());
        Assert.All(byStatus.GetProperty("items").EnumerateArray(), i => Assert.Equal(statusGroup.Key, Str(i, "productStatus")));

        // grade — so khớp không phân biệt hoa/thường, như link từ trang chủ (?grade=dx)
        var gradeGroup = all.Where(p => !string.IsNullOrEmpty(Str(p, "grade"))).GroupBy(p => Str(p, "grade")!).First();
        var byGrade = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/products?grade={gradeGroup.Key!.ToLowerInvariant()}&pageSize=100")).Content.ReadAsStreamAsync()));
        Assert.Equal(gradeGroup.Count(), byGrade.GetProperty("totalItems").GetInt32());

        // khoảng giá — dùng giá hiệu lực (salePrice nếu có, không thì price), đúng bucket "500.000đ - 1.500.000đ"
        decimal Effective(JsonElement e) => e.TryGetProperty("salePrice", out var sp) && sp.ValueKind == JsonValueKind.Number && sp.GetDecimal() < Dec(e, "price")
            ? sp.GetDecimal() : Dec(e, "price");
        var midExpected = all.Count(p => Effective(p) is >= 500_000m and <= 1_500_000m);
        var byPrice = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/products?minPrice=500000&maxPrice=1500000&pageSize=100")).Content.ReadAsStreamAsync()));
        Assert.Equal(midExpected, byPrice.GetProperty("totalItems").GetInt32());

        // sort=rating — giảm dần
        var byRating = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/products?sort=rating&pageSize=100")).Content.ReadAsStreamAsync()));
        var ratings = byRating.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("rating").GetDecimal()).ToList();
        Assert.Equal(ratings.OrderByDescending(r => r), ratings);
    }

    /// <summary>Trang thứ hai (pageSize nhỏ) không lặp sản phẩm và tổng số không phụ thuộc pageSize (R10).</summary>
    [Fact]
    public async Task Products_Pagination_SecondPageHasNoOverlapWithFirst()
    {
        SetBearer(null);
        var page1 = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/products?pageSize=6&page=1&sort=newest")).Content.ReadAsStreamAsync()));
        var page2 = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/products?pageSize=6&page=2&sort=newest")).Content.ReadAsStreamAsync()));

        var ids1 = page1.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).ToList();
        var ids2 = page2.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).ToList();

        Assert.Equal(6, ids1.Count);
        Assert.NotEmpty(ids2);
        Assert.Empty(ids1.Intersect(ids2));
        Assert.Equal(page1.GetProperty("totalItems").GetInt32(), page2.GetProperty("totalItems").GetInt32());
    }

    /// <summary>GET /api/products/facets — chỉ liệt kê Grade/Scale THẬT có trong danh mục (Sprint B2).</summary>
    [Fact]
    public async Task ProductsFacets_ReturnsRealDistinctValues()
    {
        SetBearer(null);
        var resp = await _client.GetAsync("/api/products/facets");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var data = GetData(await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync()));

        var grades = data.GetProperty("grades").EnumerateArray().Select(g => g.GetString()).ToList();
        var scales = data.GetProperty("scales").EnumerateArray().Select(sc => sc.GetString()).ToList();

        Assert.NotEmpty(grades);
        Assert.Equal(grades.Distinct().Count(), grades.Count);          // không lặp
        Assert.Equal(grades.OrderBy(g => g), grades);                   // đã sắp theo alphabet
        Assert.DoesNotContain(null, grades);
        Assert.DoesNotContain(null, scales);
    }

    /// <summary>
    /// Sprint B4 (ĐATN FR-07): admin tải ảnh lên, đặt ảnh chính, xóa ảnh — chạy trên IFileStorage giả lập
    /// (ApiTestFactory.Storage), không ghi file thật vào wwwroot/uploads. Kiểm tra nguyên vẹn vòng đời qua HTTP thật.
    /// </summary>
    [Fact]
    public async Task ProductImages_Admin_FullLifecycle_UploadSetPrimaryDelete()
    {
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var created = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("img"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var productId = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        // Ảnh đầu tiên tự động là ảnh chính.
        var first = await UploadImageAsync(productId, "image/jpeg", "a.jpg");
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstData = GetData(await JsonDocument.ParseAsync(await first.Content.ReadAsStreamAsync()));
        Assert.True(firstData.GetProperty("isPrimary").GetBoolean());
        var firstId = firstData.GetProperty("id").GetInt32();

        // Ảnh thứ hai không tự động là ảnh chính.
        var second = await UploadImageAsync(productId, "image/png", "b.png");
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var secondId = GetData(await JsonDocument.ParseAsync(await second.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        var list1 = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/products/{productId}/images")).Content.ReadAsStreamAsync()));
        Assert.Equal(2, list1.GetArrayLength());

        // Đặt ảnh thứ hai làm ảnh chính.
        var setPrimary = await _client.PutAsync($"/api/products/{productId}/images/{secondId}/primary", null);
        Assert.Equal(HttpStatusCode.OK, setPrimary.StatusCode);
        var list2 = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/products/{productId}/images")).Content.ReadAsStreamAsync()));
        var byId = list2.EnumerateArray().ToDictionary(i => i.GetProperty("id").GetInt32(), i => i.GetProperty("isPrimary").GetBoolean());
        Assert.True(byId[secondId]);
        Assert.False(byId[firstId]);

        // Đặt NGƯỢC lại về ảnh có Id nhỏ hơn — trước đây lỗi 500 vì index lọc duy nhất "1 ảnh chính/sản phẩm" bị
        // vi phạm khi bật ảnh mới trước khi tắt ảnh cũ (InMemory không kiểm index lọc nên test unit không bắt được).
        var setBack = await _client.PutAsync($"/api/products/{productId}/images/{firstId}/primary", null);
        Assert.Equal(HttpStatusCode.OK, setBack.StatusCode);
        var listBack = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/products/{productId}/images")).Content.ReadAsStreamAsync()));
        var backById = listBack.EnumerateArray().ToDictionary(i => i.GetProperty("id").GetInt32(), i => i.GetProperty("isPrimary").GetBoolean());
        Assert.True(backById[firstId]);
        Assert.False(backById[secondId]);

        // Đặt lại ảnh thứ hai làm ảnh chính để bước xóa bên dưới kiểm việc đôn ảnh còn lại lên.
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsync($"/api/products/{productId}/images/{secondId}/primary", null)).StatusCode);

        // Xóa ảnh chính hiện tại (secondId) → ảnh còn lại (firstId) phải được đôn lên làm ảnh chính.
        var del = await _client.DeleteAsync($"/api/products/{productId}/images/{secondId}");
        Assert.Equal(HttpStatusCode.OK, del.StatusCode);
        var list3 = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/products/{productId}/images")).Content.ReadAsStreamAsync()));
        Assert.Equal(1, list3.GetArrayLength());
        Assert.Equal(firstId, list3[0].GetProperty("id").GetInt32());
        Assert.True(list3[0].GetProperty("isPrimary").GetBoolean());

        SetBearer(null);
    }

    [Fact]
    public async Task ProductImages_RejectsDisallowedFileType()
    {
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var created = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("imgbad"));
        var productId = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        var resp = await UploadImageAsync(productId, "application/pdf", "not-an-image.pdf");

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        SetBearer(null);
    }

    [Fact]
    public async Task ProductImages_RequireAdminOrStaff()
    {
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var created0 = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("imgauth"));
        var productId = GetData(await JsonDocument.ParseAsync(await created0.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();
        SetBearer(null);

        // Không token → 401
        Assert.Equal(HttpStatusCode.Unauthorized, (await UploadImageAsync(productId, "image/jpeg", "x.jpg")).StatusCode);

        // Token khách hàng → 403
        SetBearer(await LoginAsync("khach", "Khach@123"));
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadImageAsync(productId, "image/jpeg", "x.jpg")).StatusCode);
        SetBearer(null);
    }

    /// <summary>Sprint B5: quản trị banner qua HTTP thật trên SQL Server — cột IsActive có DEFAULT 1 nên kiểm thêm ở DB thật
    /// rằng banner tạo ở trạng thái tắt vẫn tắt (InMemory không áp giá trị mặc định của cột).</summary>
    [Fact]
    public async Task Banners_AdminLifecycle_InactiveStaysHidden_PublicSeesOnlyActive()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/banners/all")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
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
            SetBearer(await LoginAsync("admin", "Admin@123"));
            using var bad = BannerForm("x", "javascript:alert(1)", isActive: true, withFile: false);
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsync($"/api/banners/{id}", bad)).StatusCode);

            // Bật lên → khách thấy.
            using var on = BannerForm("IT-banner-on", "/Community", isActive: true, withFile: false);
            Assert.Equal(HttpStatusCode.OK, (await _client.PutAsync($"/api/banners/{id}", on)).StatusCode);
            SetBearer(null);
            var pub2 = GetData(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/banners")).Content.ReadAsStreamAsync()));
            Assert.Contains(pub2.EnumerateArray(), b => b.GetProperty("id").GetInt32() == id);

            // Dọn: xóa banner test.
            SetBearer(await LoginAsync("admin", "Admin@123"));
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
            await _client.PostAsJsonAsync("/api/contact", new { fullName = "IT", message = "abc", email = longText + "@x.vn" }),
            await _client.PostAsJsonAsync("/api/auth/register", new { fullName = longText, userName = "it_len_" + Guid.NewGuid().ToString("N")[..6], email = $"it{Guid.NewGuid():N}@test.local", password = "Test@1234" })
        };
        foreach (var r in responses)
        {
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            var doc = await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync());
            Assert.Contains("không quá", doc.RootElement.GetProperty("errors").ToString());
        }
    }

    /// <summary>File HTML đổi đuôi thành .png (Content-Type giả) bị chặn bằng kiểm magic bytes, không lưu lên đĩa.</summary>
    [Fact]
    public async Task UploadImage_FakeContentDisguisedAsPng_400()
    {
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var created = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("sig"));
        var productId = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        var html = System.Text.Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>");
        var resp = await UploadImageAsync(productId, "image/png", "evil.png", html);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Equal(0, (await _client.GetFromJsonAsync<JsonElement>($"/api/products/{productId}/images")).GetProperty("data").GetArrayLength());

        await _client.DeleteAsync($"/api/products/{productId}");
        SetBearer(null);
    }

    /// <summary>
    /// Nhiều người cùng đặt món cuối cùng: đúng 1 đơn thành công, còn lại 400 (hết hàng) hoặc 409 (xung đột ghi) —
    /// KHÔNG được 500 (trước đây DbUpdateConcurrencyException rơi vào "lỗi hệ thống").
    /// </summary>
    [Fact]
    public async Task CreateOrder_RaceForLastItem_OneWins_NoServerError()
    {
        SetBearer(await LoginAsync("admin", "Admin@123"));
        var uid = Guid.NewGuid().ToString("N")[..8];
        var created = await _client.PostAsJsonAsync("/api/products", new
        {
            name = $"IT-Race-{uid}", slug = $"it-race-{uid}", sKU = $"IT-RACE-{uid}", categoryId = 4, price = 100_000m, stockQuantity = 1
        });
        var productId = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();
        SetBearer(null);

        var tasks = Enumerable.Range(0, 6).Select(_ => _client.PostAsJsonAsync("/api/orders", new
        {
            recipientName = "IT race", recipientPhone = "0909123456", shippingAddress = "1 Test Street",
            items = new[] { new { productId, quantity = 1 } }
        }));
        var codes = (await Task.WhenAll(tasks)).Select(r => r.StatusCode).ToList();

        Assert.Equal(1, codes.Count(c => c == HttpStatusCode.Created));
        Assert.All(codes.Where(c => c != HttpStatusCode.Created),
            c => Assert.True(c is HttpStatusCode.BadRequest or HttpStatusCode.Conflict, $"Mã trả về: {(int)c}"));
        var after = await _client.GetFromJsonAsync<JsonElement>($"/api/products/{productId}");
        Assert.Equal(0, after.GetProperty("data").GetProperty("stockQuantity").GetInt32());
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
        SetBearer(await LoginAsync("khach", "Khach@123"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PostAsJsonAsync("/api/pages", Body(true))).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        var created = await _client.PostAsJsonAsync("/api/pages", Body(true));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/pages", Body(true))).StatusCode);   // trùng slug

        SetBearer(null);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/pages/{slug}")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/pages/{id}", Body(false))).StatusCode);
        SetBearer(null);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/pages/{slug}")).StatusCode);

        SetBearer(await LoginAsync("admin", "Admin@123"));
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

    private async Task<HttpResponseMessage> UploadImageAsync(int productId, string contentType, string fileName, byte[]? body = null)
    {
        using var content = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(body ?? ImageBytes(contentType));
        bytes.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        content.Add(bytes, "file", fileName);
        return await _client.PostAsync($"/api/products/{productId}/images", content);
    }

    private static object BuildValidProduct(string prefix)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        return new
        {
            name = $"IT-Product-{prefix}-{uid}",
            slug = $"it-product-{prefix}-{uid}",
            sKU = $"IT-{prefix}-{uid}",
            categoryId = 4,
            price = 100_000m,
            stockQuantity = 5
        };
    }
}
