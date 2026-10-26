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
            if (request.Headers.TryGetValues(CorrelationId.HeaderName, out var ids))
                resp.Headers.Add("X-Test-Correlation", ids);
            return Task.FromResult(resp);
        }
    }
}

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
    [InlineData("/api/categories", "catalog")]
    [InlineData("/api/brands/3", "catalog")]
    [InlineData("/api/series", "catalog")]
    [InlineData("/uploads/products/9/a.jpg", "catalog")]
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
}
