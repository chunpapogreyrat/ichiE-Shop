using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using IchiEShop.Catalog.Application.Interfaces;
using IchiEShop.Catalog.Infrastructure;
using IchiEShop.Catalog.Infrastructure.Persistence;
using IchiEShop.Catalog.Test.TestSupport;
using IchiEShop.Contracts.Catalog;
using IchiEShop.Testing;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IchiEShop.Catalog.Test.Integration;

/// <summary>
/// Catalog service chạy thật trên SQL Server (CSDL test riêng, xóa trắng mỗi lần chạy; tự nạp 40 sản phẩm mẫu). Token do test tự
/// ký (đóng vai Identity); RabbitMQ thay bằng bus thử nghiệm của MassTransit; ảnh tải lên đi vào FakeFileStorage.
/// </summary>
public class CatalogTestFactory : WebApplicationFactory<Program>
{
    public const string TestConn =
        "Server=localhost;Database=IchiE_Catalog_IntegrationTest;Trusted_Connection=True;" +
        "TrustServerCertificate=True;MultipleActiveResultSets=True";

    public FakeFileStorage Storage { get; } = new();

    public CatalogTestFactory()
    {
        using var ctx = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>().UseSqlServer(TestConn).Options);
        ctx.Database.EnsureDeleted();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:CatalogDb", TestConn);
        builder.UseSetting("Jwt:PublicKey", TestTokens.PublicKeyBase64);
        builder.UseSetting("Jwt:MetadataAddress", "");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage>(Storage);
            services.AddMassTransitTestHarness();
        });
    }
}

/// <summary>Sản phẩm, danh mục, ảnh qua HTTP thật (chuyển từ test tích hợp của Core ở microservice G4).</summary>
[Collection("Catalog")]
public class CatalogApiTests : IClassFixture<CatalogTestFactory>
{
    private readonly CatalogTestFactory _factory;
    private readonly HttpClient _client;

    public CatalogApiTests(CatalogTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private void SetBearer(string? token) =>
        _client.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);

    private static JsonElement GetData(JsonDocument doc) => doc.RootElement.GetProperty("data");
    private static bool GetSuccess(JsonDocument doc) => doc.RootElement.GetProperty("success").GetBoolean();

    /// <summary>X-Instance (tên máy / container trả lời) chỉ có khi bật App:InstanceHeader — dùng cho demo chia tải G5.</summary>
    [Fact]
    public async Task InstanceHeader_OnlyWhenEnabled()
    {
        Assert.False((await _client.GetAsync("/health")).Headers.Contains("X-Instance"));

        using var withHeader = _factory.WithWebHostBuilder(b => b.UseSetting("App:InstanceHeader", "true"));
        var resp = await withHeader.CreateClient().GetAsync("/api/categories");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(Environment.MachineName, resp.Headers.GetValues("X-Instance").Single());
    }

    /// <summary>
    /// 3 bản Catalog khởi động CÙNG LÚC trên CSDL trống (docker compose --scale catalog=3 lần đầu): khóa sp_getapplock cho
    /// đúng một bản tạo CSDL + nạp mẫu; các bản kia chờ rồi bỏ qua — không lỗi trùng khóa, không nạp 2 lần.
    /// </summary>
    [Fact]
    public async Task ThreeInstances_StartTogether_OnEmptyDb_SeedOnce()
    {
        var conn = CatalogTestFactory.TestConn.Replace("IchiE_Catalog_IntegrationTest", "IchiE_Catalog_ScaleTest");
        var options = new DbContextOptionsBuilder<CatalogDbContext>().UseSqlServer(conn).Options;
        using (var ctx = new CatalogDbContext(options)) ctx.Database.EnsureDeleted();

        // Một host (khởi động đã nạp CSDL riêng này) → xóa trắng CSDL → 3 lời gọi nạp CÙNG LÚC, mỗi lời gọi một scope /
        // DbContext / kết nối riêng như 3 container. (Không dựng 3 host trong cùng tiến trình test: logger Serilog dùng chung.)
        await using var host = _factory.WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:CatalogDb", conn));
        host.CreateClient();
        try
        {
            using (var ctx = new CatalogDbContext(options)) ctx.Database.EnsureDeleted();
            Microsoft.Data.SqlClient.SqlConnection.ClearAllPools();

            await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Task.Run(() => host.Services.SeedCatalogAsync())));

            using var check = new CatalogDbContext(options);
            Assert.Equal(40, await check.Products.IgnoreQueryFilters().CountAsync());
            Assert.Equal(5, await check.Categories.CountAsync());
        }
        finally
        {
            Microsoft.Data.SqlClient.SqlConnection.ClearAllPools();
            using var ctx = new CatalogDbContext(options);
            ctx.Database.EnsureDeleted();
        }
    }

    /// <summary>Khởi động trên CSDL trống: tự nạp danh mục mẫu và phát toàn bộ cho Core / Inventory dựng bản sao.</summary>
    [Fact]
    public async Task Startup_SeedsCatalog_AndPublishesSnapshot()
    {
        var harness = _factory.Services.GetTestHarness();
        _ = _factory.CreateClient();
        var products = await BusWait.PublishedAsync<ProductCatalogChanged>(harness, m => m.ProductId <= 40, count: 40);
        Assert.Contains(products, p => p.PrimaryImageUrl is not null && p.Slug.Length > 0 && p.CategoryId > 0);
        await BusWait.PublishedAsync<CategoryCatalogChanged>(harness, _ => true, count: 5);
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
        SetBearer(TestTokens.Khach());
        var resp = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("cust"));
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        SetBearer(null);
    }

    /// <summary>e) Admin token → create product → 201, then GET by id → 200.</summary>
    [Fact]
    public async Task CreateProduct_AdminToken_201_AndRetrievable()
    {
        SetBearer(TestTokens.Admin());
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
        SetBearer(TestTokens.Admin());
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

        SetBearer(TestTokens.Khach());
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PostAsJsonAsync("/api/categories", body)).StatusCode);

        SetBearer(TestTokens.Admin());
        var created = await _client.PostAsJsonAsync("/api/categories", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/categories/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.DeleteAsync("/api/categories/4")).StatusCode);
        SetBearer(null);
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
        SetBearer(TestTokens.Admin());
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
        SetBearer(TestTokens.Admin());
        var created = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("imgbad"));
        var productId = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        var resp = await UploadImageAsync(productId, "application/pdf", "not-an-image.pdf");

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        SetBearer(null);
    }

    [Fact]
    public async Task ProductImages_RequireAdminOrStaff()
    {
        SetBearer(TestTokens.Admin());
        var created0 = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("imgauth"));
        var productId = GetData(await JsonDocument.ParseAsync(await created0.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();
        SetBearer(null);

        // Không token → 401
        Assert.Equal(HttpStatusCode.Unauthorized, (await UploadImageAsync(productId, "image/jpeg", "x.jpg")).StatusCode);

        // Token khách hàng → 403
        SetBearer(TestTokens.Khach());
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadImageAsync(productId, "image/jpeg", "x.jpg")).StatusCode);
        SetBearer(null);
    }

    /// <summary>File HTML đổi đuôi thành .png (Content-Type giả) bị chặn bằng kiểm magic bytes, không lưu lên đĩa.</summary>
    [Fact]
    public async Task UploadImage_FakeContentDisguisedAsPng_400()
    {
        SetBearer(TestTokens.Admin());
        var created = await _client.PostAsJsonAsync("/api/products", BuildValidProduct("sig"));
        var productId = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        var html = System.Text.Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>");
        var resp = await UploadImageAsync(productId, "image/png", "evil.png", html);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Equal(0, (await _client.GetFromJsonAsync<JsonElement>($"/api/products/{productId}/images")).GetProperty("data").GetArrayLength());

        await _client.DeleteAsync($"/api/products/{productId}");
        SetBearer(null);
    }

    /// <summary>Tạo / sửa sản phẩm phát ProductCatalogChanged cho Inventory; sửa sản phẩm KHÔNG đổi tồn (tồn chỉ đổi ở Kho hàng).</summary>
    [Fact]
    public async Task Catalog_CreateAndUpdate_PublishEvents_UpdateKeepsStock()
    {
        var harness = _factory.Services.GetTestHarness();
        SetBearer(TestTokens.Admin());
        var uid = Guid.NewGuid().ToString("N")[..8];
        var body = new { name = $"IT-Cat-{uid}", slug = $"it-cat-{uid}", sKU = $"IT-CAT-{uid}", categoryId = 4, price = 100_000m, stockQuantity = 7, supplierId = 2 };
        var created = await _client.PostAsJsonAsync("/api/products", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var productId = GetData(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();

        var first = (await BusWait.PublishedAsync<ProductCatalogChanged>(harness, m => m.ProductId == productId)).Single();
        Assert.Equal((body.sKU, 7, (int?)2, false), (first.Sku, first.InitialStock, first.SupplierId, first.IsDeleted));

        var updated = await _client.PutAsJsonAsync($"/api/products/{productId}", body with { stockQuantity = 999 });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(7, GetData(await JsonDocument.ParseAsync(await updated.Content.ReadAsStreamAsync())).GetProperty("stockQuantity").GetInt32());
        await BusWait.PublishedAsync<ProductCatalogChanged>(harness, m => m.ProductId == productId, count: 2);

        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/products/{productId}")).StatusCode);
        await BusWait.PublishedAsync<ProductCatalogChanged>(harness, m => m.ProductId == productId && m.IsDeleted);
        SetBearer(null);
    }

    // ─────────────────────── helpers ───────────────────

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
