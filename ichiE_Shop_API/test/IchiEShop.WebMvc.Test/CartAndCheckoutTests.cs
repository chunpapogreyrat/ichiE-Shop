using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IchiEShop.WebMvc.Test;

/// <summary>
/// Giỏ hàng và trang Thanh toán khi API trục trặc: giỏ của khách không được mất, mã giảm giá hết hiệu lực phải được nói rõ,
/// và gửi lại form đặt hàng vẫn mang cùng một mã lần đặt.
/// </summary>
public sealed class CartAndCheckoutTests : IDisposable
{
    private readonly MvcFactory _factory = new();
    private readonly HttpClient _web;

    public CartAndCheckoutTests() =>
        _web = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public void Dispose() => _factory.Dispose();

    private FakeApi Api => _factory.Api;

    private async Task<HttpResponseMessage> PostAsync(string url, params (string Key, string Value)[] fields)
    {
        var token = (await JsonAsync(await _web.GetAsync("/Cart/Token"))).GetProperty("token").GetString()!;
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent(fields.Select(f => KeyValuePair.Create(f.Key, f.Value))
                .Append(KeyValuePair.Create("__RequestVerificationToken", token)))
        };
        if (!url.StartsWith("/Checkout")) request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        return await _web.SendAsync(request);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;

    private async Task<(int Items, int Count, string? Notice)> CartAsync()
    {
        var s = await JsonAsync(await _web.GetAsync("/Cart/Summary"));
        return (s.GetProperty("items").GetArrayLength(), s.GetProperty("count").GetInt32(), s.GetProperty("unloadedNotice").GetString());
    }

    private static string Hidden(string html, string name) =>
        Regex.Match(html, $"name=\"{name}\"[^>]*?value=\"([^\"]*)\"").Groups[1].Value;

    private async Task<string> HtmlAsync(string url) => WebUtility.HtmlDecode(await (await _web.GetAsync(url)).Content.ReadAsStringAsync());

    private Task<HttpResponseMessage> PlaceAsync(string requestId, string coupon = "") => PostAsync("/Checkout/Place",
        ("RecipientName", "Khách"), ("RecipientPhone", "0909123456"), ("ShippingAddress", "1 Đường Thử"),
        ("PaymentMethod", "COD"), ("CouponCode", coupon), ("RequestId", requestId));

    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task ProductServiceDown_CartIsKept_AndComesBack(HttpStatusCode failure)
    {
        await PostAsync("/Cart/Add", ("productId", "5"), ("quantity", "2"));
        Assert.Equal((1, 2, null), await CartAsync());

        Api.Broken["/api/products/"] = failure;
        var down = await CartAsync();
        Assert.Equal((0, 2), (down.Items, down.Count));
        Assert.Contains("vẫn còn nguyên", down.Notice);
        var page = await HtmlAsync("/Cart");
        Assert.Contains("Chưa tải được giỏ hàng", page);
        Assert.DoesNotContain("Giỏ hàng của bạn đang trống", page);
        Assert.Equal("/Cart", (await _web.GetAsync("/Checkout")).Headers.Location?.ToString());   // chưa cho thanh toán giỏ thiếu món

        Api.Broken.Clear();
        Assert.Equal((1, 2, null), await CartAsync());
    }

    [Fact]
    public async Task ProductReallyGone_IsRemovedFromCart()
    {
        await PostAsync("/Cart/Add", ("productId", "5"), ("quantity", "1"));
        Api.Broken["/api/products/5"] = HttpStatusCode.NotFound;
        Assert.Equal((0, 0, null), await CartAsync());
        Api.Broken.Clear();
        Assert.Equal((0, 0, null), await CartAsync());
    }

    [Fact]
    public async Task UsedItem_KeptWhenUsedListFails_OtherLinesStillShown()
    {
        await PostAsync("/Cart/Add", ("productId", "6"), ("consignmentItemId", "77"));
        await PostAsync("/Cart/Add", ("productId", "5"), ("quantity", "1"));

        Api.Broken["used-options"] = HttpStatusCode.ServiceUnavailable;
        var down = await CartAsync();
        Assert.Equal((1, 2), (down.Items, down.Count));
        Assert.NotNull(down.Notice);

        Api.Broken.Clear();
        Assert.Equal((2, 2, null), await CartAsync());
    }

    [Fact]
    public async Task Coupon_KeptWhenCheckFails_DroppedWithReasonWhenInvalid()
    {
        await PostAsync("/Cart/Add", ("productId", "5"), ("quantity", "1"));
        await PostAsync("/Cart/ApplyCoupon", ("code", "GIAM50"));

        Api.Broken["/api/coupons/"] = HttpStatusCode.BadGateway;
        Assert.Contains("Chưa kiểm tra được mã GIAM50", await HtmlAsync("/Cart"));
        Api.Broken.Clear();
        Assert.Contains("Mã GIAM50 đang được áp dụng", await HtmlAsync("/Cart"));

        Api.Coupon = new() { ["valid"] = false, ["message"] = "Mã giảm giá đã hết hạn." };
        Assert.Contains("Đã bỏ mã GIAM50: Mã giảm giá đã hết hạn.", await HtmlAsync("/Cart"));
        Assert.DoesNotContain("GIAM50", await HtmlAsync("/Cart"));
    }

    [Fact]
    public async Task Checkout_NewRequestIdPerVisit_SentWithOrder()
    {
        await PostAsync("/Cart/Add", ("productId", "5"), ("quantity", "1"));
        var first = Hidden(await HtmlAsync("/Checkout"), "RequestId");
        var second = Hidden(await HtmlAsync("/Checkout"), "RequestId");
        Assert.Matches("^[0-9a-f]{32}$", first);
        Assert.NotEqual(first, second);

        // API từ chối (vd mất kết nối giữa chừng): trang hiện lại giữ nguyên mã, lần bấm sau không tạo đơn thứ hai.
        Api.RejectOrder = "Sản phẩm không đủ tồn kho.";
        var again = await (await PlaceAsync(second)).Content.ReadAsStringAsync();
        Assert.Equal(second, Hidden(again, "RequestId"));
        Api.RejectOrder = null;
        var done = await PlaceAsync(second);

        Assert.Equal("/Checkout/Success?code=ICE261213000001", done.Headers.Location?.ToString());
        Assert.Equal(2, Api.OrderBodies.Count);
        Assert.All(Api.OrderBodies, b => Assert.Equal(second, JsonDocument.Parse(b).RootElement.GetProperty("requestId").GetString()));
        Assert.Equal((0, 0, null), await CartAsync());
    }

    [Fact]
    public async Task Checkout_CouponExpiredAtOrderTime_ShowsReasonAndNewTotal_WithoutCoupon()
    {
        await PostAsync("/Cart/Add", ("productId", "5"), ("quantity", "1"));
        await PostAsync("/Cart/ApplyCoupon", ("code", "GIAM50"));
        var page = await HtmlAsync("/Checkout");
        Assert.Equal("GIAM50", Hidden(page, "CouponCode"));
        Assert.Contains("data-discount=\"50000\"", page);

        // Giữa lúc xem trang và lúc bấm đặt, mã hết lượt.
        Api.Coupon = new() { ["valid"] = false, ["message"] = "Mã giảm giá đã hết lượt sử dụng." };
        Api.RejectOrder = "Mã giảm giá đã hết lượt sử dụng. Đơn chưa được tạo.";
        var back = WebUtility.HtmlDecode(await (await PlaceAsync(Hidden(page, "RequestId"), "GIAM50")).Content.ReadAsStringAsync());

        Assert.Contains("Đơn chưa được tạo.", back);
        Assert.Contains("Đã bỏ mã GIAM50: Mã giảm giá đã hết lượt sử dụng.", back);
        Assert.Equal("", Hidden(back, "CouponCode"));
        Assert.Contains("data-discount=\"0\"", back);
        Assert.DoesNotContain("GIAM50", await HtmlAsync("/Cart"));
    }
}
