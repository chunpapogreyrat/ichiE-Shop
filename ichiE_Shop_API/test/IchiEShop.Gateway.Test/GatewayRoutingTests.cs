using System.Net;
using IchiEShop.ServiceDefaults;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Forwarder;

namespace IchiEShop.Gateway.Test;

/// <summary>
/// Gateway chạy thật (bảng route trong appsettings.json), nhưng thay HttpClient chuyển tiếp bằng một "service giả" trả
/// lại tên cluster nhận request — không cần chạy Core/Identity/Catalog/Inventory mà vẫn kiểm được đường dẫn nào đi đâu.
/// </summary>
public class GatewayFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(s => s.AddSingleton<IForwarderHttpClientFactory, EchoClientFactory>());
    }

    private sealed class EchoClientFactory : IForwarderHttpClientFactory
    {
        public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) => new(new EchoHandler(context.ClusterId));
    }

    private sealed class EchoHandler(string cluster) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var resp = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") };
            resp.Headers.Add("X-Test-Cluster", cluster);
            resp.Headers.Add("X-Test-Path", request.RequestUri!.PathAndQuery);
            resp.Headers.Add("X-Test-Destination", request.RequestUri!.Authority);
            if (request.Headers.TryGetValues(CorrelationId.HeaderName, out var ids))
                resp.Headers.Add("X-Test-Correlation", ids);
            return Task.FromResult(resp);
        }
    }
}

// Cùng collection = không chạy song song: logger khởi động của Serilog là biến tĩnh, hai Gateway dựng cùng lúc sẽ giẫm nhau.
[Collection("Gateway")]
public class GatewayRoutingTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string Header(HttpResponseMessage r, string name) =>
        r.Headers.TryGetValues(name, out var v) ? string.Join(",", v) : "";

    [Theory]
    [InlineData("/api/auth/login", "identity")]
    [InlineData("/api/auth", "identity")]
    [InlineData("/api/users/abc", "identity")]
    [InlineData("/api/products", "catalog")]
    [InlineData("/api/products/5", "catalog")]
    [InlineData("/api/products/facets", "catalog")]
    [InlineData("/api/Products/5/images", "catalog")]          // không phân biệt hoa thường
    [InlineData("/api/products/5/reviews", "core")]            // đánh giá ở Core dù nằm dưới /api/products
    [InlineData("/api/products/5/reviews/eligibility", "core")]
    [InlineData("/api/products/5/comments", "core")]
    [InlineData("/api/products/5/comments/7", "core")]
    [InlineData("/api/categories", "catalog")]
    [InlineData("/api/brands/3", "catalog")]
    [InlineData("/api/series", "catalog")]
    [InlineData("/uploads/products/9/a.jpg", "catalog")]
    [InlineData("/uploads/avatars/a.jpg", "identity")]
    [InlineData("/uploads/blog/9/a.jpg", "core")]
    [InlineData("/api/inventory/movements", "inventory")]
    [InlineData("/api/suppliers", "inventory")]
    [InlineData("/api/orders/track", "core")]
    [InlineData("/api/productsx", "core")]                     // chỉ khớp đúng đoạn đường dẫn, không khớp tiền tố chữ
    [InlineData("/swagger/index.html", "core")]
    public async Task Path_GoesToExpectedService(string path, string cluster)
    {
        var resp = await _client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(cluster, Header(resp, "X-Test-Cluster"));
    }

    [Fact]
    public async Task PathAndQuery_ForwardedUnchanged()
    {
        var resp = await _client.GetAsync("/api/products?page=2&sort=price-asc");
        Assert.Equal("/api/products?page=2&sort=price-asc", Header(resp, "X-Test-Path"));
    }

    [Fact]
    public async Task Health_AnsweredByGatewayItself()
    {
        var resp = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("", Header(resp, "X-Test-Cluster"));
        Assert.Equal("Healthy", await resp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CorrelationId_CreatedAndPassedToService()
    {
        var resp = await _client.GetAsync("/api/orders/track");
        var id = Header(resp, CorrelationId.HeaderName);
        Assert.True(CorrelationId.IsValid(id));
        Assert.Equal(id, Header(resp, "X-Test-Correlation"));
    }

    [Fact]
    public async Task CorrelationId_FromCaller_Kept()
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/products");
        req.Headers.Add(CorrelationId.HeaderName, "mvc-req-123");
        var resp = await _client.SendAsync(req);
        Assert.Equal("mvc-req-123", Header(resp, "X-Test-Correlation"));
        Assert.Equal("mvc-req-123", Header(resp, CorrelationId.HeaderName));
    }

    [Theory]
    [InlineData("a;b")]
    [InlineData("a b")]
    [InlineData("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]   // 65 ký tự
    public async Task CorrelationId_Invalid_Replaced(string bad)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/products");
        req.Headers.TryAddWithoutValidation(CorrelationId.HeaderName, bad);
        var resp = await _client.SendAsync(req);
        var forwarded = Header(resp, "X-Test-Correlation");
        Assert.NotEqual(bad, forwarded);
        Assert.True(CorrelationId.IsValid(forwarded));
    }

    [Fact]
    public async Task SecurityHeaders_OnGatewayResponses()
    {
        var resp = await _client.GetAsync("/health");
        Assert.Equal("nosniff", Header(resp, "X-Content-Type-Options"));
        Assert.Equal("SAMEORIGIN", Header(resp, "X-Frame-Options"));
    }

    /// <summary>
    /// Nhiều bản Catalog (G5 — docker compose --scale catalog=3): cluster "catalog" chia lần lượt (RoundRobin) cho từng bản,
    /// mỗi bản nhận số yêu cầu như nhau. Trong Docker các bản do DNS tìm ra; ở đây khai báo thẳng 3 địa chỉ.
    /// </summary>
    [Fact]
    public async Task Catalog_ManyInstances_RoundRobinEvenly()
    {
        using var scaled = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Yarp:Clusters:catalog:Destinations:catalog-1:Address", "http://catalog-a:8080/");
            b.UseSetting("Yarp:Clusters:catalog:Destinations:catalog-2:Address", "http://catalog-b:8080/");
            b.UseSetting("Yarp:Clusters:catalog:Destinations:catalog-3:Address", "http://catalog-c:8080/");
        });
        var client = scaled.CreateClient();

        var hits = new List<string>();
        for (var i = 0; i < 30; i++)
        {
            var resp = await client.GetAsync("/api/products?page=" + i);
            Assert.Equal("catalog", Header(resp, "X-Test-Cluster"));
            hits.Add(Header(resp, "X-Test-Destination"));
        }

        var perInstance = hits.GroupBy(h => h).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(new[] { "catalog-a:8080", "catalog-b:8080", "catalog-c:8080" }, perInstance.Keys.Order().ToArray());
        Assert.All(perInstance.Values, n => Assert.Equal(10, n));
        // Đánh giá sản phẩm vẫn về Core, không bị chia sang Catalog.
        Assert.Equal("core", Header(await client.GetAsync("/api/products/1/reviews"), "X-Test-Cluster"));
    }
}
