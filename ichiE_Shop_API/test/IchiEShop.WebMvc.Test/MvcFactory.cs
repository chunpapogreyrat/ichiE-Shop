using System.Net;
using System.Net.Http.Json;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.WebMvc.Test;

/// <summary>
/// API Gateway giả: trả dữ liệu theo đường dẫn, và "hỏng" theo ý muốn để thử lúc dịch vụ phía sau lỗi tạm thời.
/// </summary>
public sealed class FakeApi : HttpMessageHandler
{
    public const int ProductId = 5;
    public const int UsedProductId = 6;
    public const int UsedItemId = 77;

    /// <summary>Đường dẫn chứa chuỗi này thì trả mã lỗi tương ứng.</summary>
    public Dictionary<string, HttpStatusCode> Broken { get; } = new();
    public Dictionary<string, object> Coupon { get; set; } = new() { ["valid"] = true, ["message"] = "Áp dụng mã thành công.", ["discountAmount"] = 50_000m };
    /// <summary>Câu từ chối khi đặt hàng (null = nhận đơn).</summary>
    public string? RejectOrder { get; set; }
    public List<string> OrderBodies { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri!.PathAndQuery;
        foreach (var (part, status) in Broken)
            if (path.Contains(part)) return new HttpResponseMessage(status) { Content = new StringContent("upstream error") };

        if (path.StartsWith("/api/products/")) return Ok(Product(int.Parse(path["/api/products/".Length..])));
        if (path.StartsWith("/api/consignment/used-options"))
            return Ok(new[] { new { consignmentItemId = UsedItemId, conditionLabel = "Như mới", price = 80_000m } });
        if (path == "/api/coupons/validate") return Ok(Coupon);
        if (path == "/api/orders" && request.Method == HttpMethod.Post)
        {
            OrderBodies.Add(await request.Content!.ReadAsStringAsync(ct));
            return RejectOrder is null
                ? Ok(new { orderCode = "ICE261213000001", recipientName = "Khách", shippingAddress = "1 Đường Thử", paymentMethod = "COD", paymentStatus = "Unpaid", orderStatus = "Pending" })
                : new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { success = false, message = RejectOrder }) };
        }
        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private static object Product(int id) => new
    {
        id, name = "Mô hình " + id, slug = "mo-hinh-" + id, price = 200_000m, stockQuantity = 10, productStatus = "Available",
        variants = Array.Empty<object>(), images = Array.Empty<object>(), usedOptions = Array.Empty<object>()
    };

    private static HttpResponseMessage Ok(object data) =>
        new(HttpStatusCode.OK) { Content = JsonContent.Create(new { success = true, data }) };
}

/// <summary>Web MVC chạy thật trong bộ nhớ, chỉ thay API Gateway bằng <see cref="FakeApi"/>.</summary>
public sealed class MvcFactory : WebApplicationFactory<Program>
{
    public FakeApi Api { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ApiBaseUrl", "http://gateway.test/");
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<ApiClient>().ConfigurePrimaryHttpMessageHandler(() => Api).SetHandlerLifetime(Timeout.InfiniteTimeSpan);
            services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());   // không đụng khóa thật của máy
        });
    }
}
