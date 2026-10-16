using System.Net;
using IchiEShop.Application.Common;

namespace IchiEShop.Test.Services;

/// <summary>Chạy sau Cloudflare: chỉ tin header IP chuyển tiếp khi kết nối đến từ Cloudflare hoặc localhost (Tunnel).</summary>
public class ReverseProxyTests
{
    [Theory]
    [InlineData("173.245.48.10", true)]    // Cloudflare
    [InlineData("104.21.3.4", true)]       // Cloudflare (104.16.0.0/13)
    [InlineData("2606:4700::1111", true)]  // Cloudflare IPv6
    [InlineData("127.0.0.1", true)]        // cloudflared chạy cùng máy
    [InlineData("::1", true)]
    [InlineData("8.8.8.8", false)]         // người ngoài tự gắn CF-Connecting-IP → không được tin
    [InlineData("192.168.1.20", false)]    // máy trong mạng LAN
    public void TrustedNetworks_OnlyCloudflareAndLoopback(string ip, bool trusted)
    {
        var networks = ReverseProxy.TrustedNetworks();
        Assert.Equal(trusted, networks.Any(n => n.Contains(IPAddress.Parse(ip))));
    }

    [Fact]
    public void ExtraNetworks_Added_InvalidOneFailsFast()
    {
        Assert.Contains(ReverseProxy.TrustedNetworks(new[] { "10.0.0.0/8" }), n => n.Contains(IPAddress.Parse("10.1.2.3")));
        Assert.Throws<InvalidOperationException>(() => ReverseProxy.TrustedNetworks(new[] { "khong-phai-ip" }));
    }

    [Theory]
    [InlineData("Cloudflare", true)]
    [InlineData(" cloudflare ", true)]
    [InlineData("None", false)]
    [InlineData(null, false)]
    public void Mode(string? value, bool expected) => Assert.Equal(expected, ReverseProxy.IsCloudflare(value));
}
