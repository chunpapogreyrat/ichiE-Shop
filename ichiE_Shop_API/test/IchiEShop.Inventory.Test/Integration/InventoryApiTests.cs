using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using IchiEShop.Contracts.Catalog;
using IchiEShop.Contracts.Inventory;
using IchiEShop.Contracts.Ordering;
using IchiEShop.Inventory.Infrastructure.Persistence;
using IchiEShop.Testing;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Inventory.Test.Integration;

/// <summary>
/// Inventory service chạy thật trên SQL Server (CSDL test riêng, xóa trắng mỗi lần chạy). Token do test tự ký (đóng vai
/// Identity); RabbitMQ thay bằng bus thử nghiệm của MassTransit — vẫn qua inbox/outbox thật trên SQL Server.
/// </summary>
public class InventoryTestFactory : WebApplicationFactory<Program>
{
    public const string TestConn =
        "Server=localhost;Database=IchiE_Inventory_IntegrationTest;Trusted_Connection=True;" +
        "TrustServerCertificate=True;MultipleActiveResultSets=True";

    public InventoryTestFactory()
    {
        using var ctx = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlServer(TestConn).Options);
        ctx.Database.EnsureDeleted();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:InventoryDb", TestConn);
        builder.UseSetting("Jwt:PublicKey", TestTokens.PublicKeyBase64);
        builder.UseSetting("Jwt:MetadataAddress", "");
        builder.ConfigureTestServices(services => services.AddMassTransitTestHarness());
    }
}

[Collection("Inventory")]
public class InventoryApiTests : IClassFixture<InventoryTestFactory>
{
    private readonly InventoryTestFactory _factory;
    private readonly HttpClient _client;

    public InventoryApiTests(InventoryTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private ITestHarness Harness => _factory.Services.GetTestHarness();

    private void SetBearer(string? token) =>
        _client.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);

    private static JsonElement Data(JsonDocument doc) => doc.RootElement.GetProperty("data");

    private static int NewProductId() => Random.Shared.Next(100_000, 999_999);

    private async Task CatalogAsync(int productId, int initial, params (int Id, int Initial)[] variants)
    {
        var change = new ProductCatalogChanged
        {
            ProductId = productId, Name = "IT " + productId, Sku = "IT-" + productId, SupplierId = 1, InitialStock = initial,
            Variants = variants.Select(v => new CatalogVariant { VariantId = v.Id, Label = "V" + v.Id, InitialStock = v.Initial }).ToList(),
            ChangedAt = DateTime.UtcNow
        };
        await Harness.Bus.Publish(change);
        await BusWait.ConsumedAsync<ProductCatalogChanged>(Harness, m => m.ProductId == productId);
    }

    private async Task<int> StockAsync(int productId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        return (await db.Products.AsNoTracking().SingleAsync(p => p.ProductId == productId)).Quantity;
    }

    private async Task<List<IchiEShop.Inventory.Domain.StockReservation>> ReservationsAsync(List<int> orderIds, int expected)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            var rows = await db.Reservations.AsNoTracking().Where(r => orderIds.Contains(r.OrderId)).ToListAsync();
            if (rows.Count >= expected) return rows;
            Assert.True(DateTime.UtcNow < deadline, $"Hết giờ chờ kho xử lý đơn: {rows.Count}/{expected}.");
            await Task.Delay(50);
        }
    }

    [Fact]
    public async Task SeededSuppliers_AndHealth()
    {
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health")).StatusCode);
        SetBearer(TestTokens.Admin());
        var list = Data(await JsonDocument.ParseAsync(await (await _client.GetAsync("/api/suppliers")).Content.ReadAsStreamAsync()));
        Assert.Contains(list.EnumerateArray(), s => s.GetProperty("name").GetString() == "Bandai Namco");
        SetBearer(null);
    }

    /// <summary>Chỉ Admin/Staff; trạng thái không hợp lệ → 400; tạo/sửa/xóa hợp lệ (chuyển từ test Core).</summary>
    [Fact]
    public async Task Suppliers_Crud_StaffOnly_InvalidStatus400()
    {
        SetBearer(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/suppliers")).StatusCode);
        SetBearer(TestTokens.Khach());
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/suppliers")).StatusCode);

        SetBearer(TestTokens.Admin());
        var name = "IT Supplier " + Guid.NewGuid().ToString("N")[..6];
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/suppliers", new { name, status = "Nope" })).StatusCode);
        var created = await _client.PostAsJsonAsync("/api/suppliers", new { name, status = "Pre-order", country = "Nhật Bản" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = Data(await JsonDocument.ParseAsync(await created.Content.ReadAsStreamAsync())).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync($"/api/suppliers/{id}", new { name, status = "Tạm dừng" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.DeleteAsync($"/api/suppliers/{id}")).StatusCode);
        SetBearer(null);
    }

    /// <summary>Nhập kho qua API → phát ProductStockChanged (tồn mới, phiên bản tăng); lịch sử có phiếu "Nhập ban đầu" + "Nhập kho".</summary>
    [Fact]
    public async Task Import_ViaApi_PublishesStockChanged_HistoryHasInitialAndImport()
    {
        var pid = NewProductId();
        await CatalogAsync(pid, 4);
        SetBearer(TestTokens.Admin());
        var resp = await _client.PostAsJsonAsync("/api/inventory/import", new { productId = pid, quantity = 6, supplierId = 1 });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var changed = await BusWait.PublishedAsync<ProductStockChanged>(Harness, m => m.ProductId == pid && m.Quantity == 10);
        Assert.True(changed.Last().Version >= 2);
        var history = Data(await JsonDocument.ParseAsync(await (await _client.GetAsync($"/api/inventory/movements?productId={pid}")).Content.ReadAsStreamAsync()));
        Assert.Equal(new[] { "Import", "Initial" }, history.GetProperty("items").EnumerateArray().Select(m => m.GetProperty("type").GetString()));
        SetBearer(null);
    }

    /// <summary>
    /// Saga qua bus: 6 đơn cùng lúc tranh món cuối cùng (tồn 1). Inventory xử lý song song, khóa lạc quan (RowVersion) +
    /// thử lại → đúng 1 đơn giữ được hàng, 5 đơn bị từ chối, tồn về 0 — không bao giờ bán quá tồn. Hủy đơn thắng → tồn về 1.
    /// </summary>
    [Fact]
    public async Task Saga_SixOrdersRaceForLastItem_ExactlyOneReserved_CancelReturnsStock()
    {
        var pid = NewProductId();
        await CatalogAsync(pid, 1);
        var orderIds = Enumerable.Range(0, 6).Select(_ => Random.Shared.Next(1_000_000, int.MaxValue)).ToList();

        await Task.WhenAll(orderIds.Select(id => Harness.Bus.Publish(new OrderPlaced
        {
            OrderId = id, OrderCode = "ICE" + id,
            Lines = new[] { new OrderLine { ProductId = pid, Quantity = 1, DisplayName = "Món cuối" } },
            PlacedAt = DateTime.UtcNow
        })));

        // Kết quả kiểm trong CSDL kho (phiếu giữ hàng theo đơn). Ghi chú: sự kiện StockReserved / StockReservationFailed do
        // consumer phát qua outbox không hiện trong harness.Published của bộ test MassTransit — nên không đếm ở đó.
        var reservations = await ReservationsAsync(orderIds, 6);
        Assert.Single(reservations, r => r.Status == "Reserved");
        Assert.Equal(5, reservations.Count(r => r.Status == "Failed"));
        Assert.All(reservations.Where(r => r.Status == "Failed"), r => Assert.Contains("không đủ tồn kho", r.FailReason));
        Assert.Equal(0, await StockAsync(pid));

        var winner = reservations.Single(r => r.Status == "Reserved");
        await Harness.Bus.Publish(new OrderCancelled { OrderId = winner.OrderId, OrderCode = winner.OrderCode, CancelledAt = DateTime.UtcNow });
        await BusWait.ConsumedAsync<OrderCancelled>(Harness, m => m.OrderId == winner.OrderId);
        Assert.Equal(1, await StockAsync(pid));
        Assert.Equal("Released", (await ReservationsAsync(new List<int> { winner.OrderId }, 1)).Single().Status);
    }

    /// <summary>Tài khoản bị khóa (sự kiện từ Identity) → token đang dùng bị từ chối ở Inventory (bản sao tài khoản riêng của Inventory).</summary>
    [Fact]
    public async Task LockedAccount_FromIdentityEvent_Rejected()
    {
        var id = "inv-staff-" + Guid.NewGuid().ToString("N")[..6];
        var token = TestTokens.Create(id, id, "Staff", issuedAt: DateTime.UtcNow.AddMinutes(-5));
        SetBearer(token);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/inventory/movements")).StatusCode);

        var now = DateTime.UtcNow;
        await Harness.Bus.Publish(new IchiEShop.Contracts.Identity.UserAccountChanged
        {
            UserId = id, UserName = id, Role = "Staff", Status = "Locked", SecurityStamp = TestTokens.DefaultStamp,
            SecurityStampChangedAt = now.AddMinutes(-10), CreatedAt = now.AddDays(-1), ChangedAt = now
        });
        await BusWait.ConsumedAsync<IchiEShop.Contracts.Identity.UserAccountChanged>(Harness, m => m.UserId == id);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/inventory/movements")).StatusCode);
        SetBearer(null);
    }
}
