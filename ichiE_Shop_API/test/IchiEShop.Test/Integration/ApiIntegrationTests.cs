using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace IchiEShop.Test.Integration;

/// <summary>
/// All integration tests in one class so xUnit runs them sequentially
/// (single test runner instance → no DB race conditions).
/// </summary>
[Collection("Integration")]
public class ApiIntegrationTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ApiIntegrationTests(ApiTestFactory factory)
    {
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

    /// <summary>i) POST /api/coupons/validate with GUNDAM15 coupon → valid, discount > 0.</summary>
    [Fact]
    public async Task ValidateCoupon_Gundam15_ReturnsDiscount()
    {
        SetBearer(null);
        var resp = await _client.PostAsJsonAsync("/api/coupons/validate",
            new { code = "GUNDAM15", subtotal = 1_000_000m });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
        Assert.True(GetSuccess(doc));
        var data = GetData(doc);
        Assert.True(data.GetProperty("valid").GetBoolean(), "GUNDAM15 should be valid");
        Assert.True(data.GetProperty("discountAmount").GetDecimal() > 0);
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

    // ─────────────────────── private helpers ───────────────────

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
