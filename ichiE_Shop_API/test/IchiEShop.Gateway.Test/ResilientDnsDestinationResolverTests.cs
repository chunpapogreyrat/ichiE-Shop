using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Yarp.ReverseProxy.Configuration;

namespace IchiEShop.Gateway.Test;

/// <summary>
/// DNS nội bộ của Docker, bản giả: bảng tên → IP sửa được giữa chừng. Tên không có trong bảng thì báo lỗi như DNS thật khi
/// container của tên đó đang bị thay.
/// </summary>
internal sealed class FakeDns
{
    private readonly ConcurrentDictionary<string, string[]> _hosts = new();

    public string[] this[string host] { set => _hosts[host] = value; }

    public void Remove(string host) => _hosts.TryRemove(host, out _);

    public Task<IPAddress[]> LookupAsync(string host, CancellationToken ct) => _hosts.TryGetValue(host, out var ips)
        ? Task.FromResult(ips.Select(IPAddress.Parse).ToArray())
        : Task.FromException<IPAddress[]>(new SocketException((int)SocketError.HostNotFound));
}

public class ResilientDnsDestinationResolverTests
{
    private static readonly DnsDiscoveryOptions Options = new()
    {
        RefreshPeriod = TimeSpan.FromMinutes(10),
        RetryPeriod = TimeSpan.FromMilliseconds(100),
        LookupTimeout = TimeSpan.FromMilliseconds(200),
    };

    private readonly FakeDns _dns = new();

    private ResilientDnsDestinationResolver Resolver(HostLookup? lookup = null) =>
        new(lookup ?? _dns.LookupAsync, Options, NullLogger<ResilientDnsDestinationResolver>.Instance);

    private static Dictionary<string, DestinationConfig> One(string name, string address) =>
        new() { [name] = new DestinationConfig { Address = address } };

    /// <summary>True nếu change token báo trong thời gian cho trước (YARP sẽ nạp lại, tức là tra DNS lại).</summary>
    private static async Task<bool> FiresWithinAsync(Yarp.ReverseProxy.ServiceDiscovery.ResolvedDestinationCollection result, TimeSpan time)
    {
        var fired = new TaskCompletionSource();
        using var _ = result.ChangeToken!.RegisterChangeCallback(_ => fired.TrySetResult(), null);
        return await Task.WhenAny(fired.Task, Task.Delay(time)) == fired.Task;
    }

    [Fact]
    public async Task ManyAddresses_OneDestinationEach_HostKept()
    {
        _dns["catalog"] = ["172.18.0.4", "172.18.0.5", "172.18.0.6"];

        var result = await Resolver().ResolveDestinationsAsync(One("catalog-1", "http://catalog:8080/"), default);

        Assert.Equal(["catalog-1[172.18.0.4]", "catalog-1[172.18.0.5]", "catalog-1[172.18.0.6]"], result.Destinations.Keys.Order());
        Assert.Equal("http://172.18.0.5:8080/", result.Destinations["catalog-1[172.18.0.5]"].Address);
        Assert.All(result.Destinations.Values, d => Assert.Equal("catalog:8080", d.Host));
        // Mọi tên đều ổn thì theo nhịp làm mới thường, không tra lại dồn dập.
        Assert.False(await FiresWithinAsync(result, TimeSpan.FromMilliseconds(500)));
    }

    [Fact]
    public async Task ExplicitHostKept_HealthAddressResolved()
    {
        _dns["catalog"] = ["172.18.0.4"];
        var destinations = new Dictionary<string, DestinationConfig>
        {
            ["catalog-1"] = new() { Address = "http://catalog:8080/base/", Host = "shop.test", Health = "http://catalog:9090/" },
        };

        var config = (await Resolver().ResolveDestinationsAsync(destinations, default)).Destinations["catalog-1[172.18.0.4]"];

        Assert.Equal("http://172.18.0.4:8080/base/", config.Address);
        Assert.Equal("http://172.18.0.4:9090/", config.Health);
        Assert.Equal("shop.test", config.Host);
    }

    [Fact]
    public async Task UnknownName_KeptAsName_RetriedSoon_OthersStillResolved()
    {
        _dns["catalog"] = ["172.18.0.4"];
        var destinations = One("catalog-1", "http://catalog:8080/");
        destinations["old-1"] = new DestinationConfig { Address = "http://catalog-old:8080/" };

        var result = await Resolver().ResolveDestinationsAsync(destinations, default);

        Assert.Equal(["catalog-1[172.18.0.4]", "old-1"], result.Destinations.Keys.Order());
        Assert.Equal("http://catalog-old:8080/", result.Destinations["old-1"].Address);
        Assert.True(await FiresWithinAsync(result, TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task NoIPv4Address_TreatedAsUnresolved()
    {
        _dns["core"] = [];

        var result = await Resolver().ResolveDestinationsAsync(One("core-1", "http://core:8080/"), default);

        Assert.Equal("core-1", Assert.Single(result.Destinations).Key);
        Assert.True(await FiresWithinAsync(result, TimeSpan.FromSeconds(10)));
    }

    /// <summary>DNS treo (không trả lời cũng không báo lỗi) không được giữ chân cả lượt nạp cấu hình.</summary>
    [Fact]
    public async Task HangingLookup_GivenUpAfterTimeout()
    {
        var never = new TaskCompletionSource<IPAddress[]>();

        var result = await Resolver((_, _) => never.Task)
            .ResolveDestinationsAsync(One("core-1", "http://core:8080/"), default).AsTask().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal("core-1", Assert.Single(result.Destinations).Key);
    }

    [Fact]
    public async Task CallerCancels_NotSwallowed()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await Resolver((_, _) => new TaskCompletionSource<IPAddress[]>().Task)
                .ResolveDestinationsAsync(One("core-1", "http://core:8080/"), cts.Token));
    }
}

/// <summary>Gateway chạy thật với <c>Gateway:DnsDiscovery=true</c>, chỉ DNS và service phía sau là giả.</summary>
[Collection("Gateway")]
public class GatewayDnsDiscoveryTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    private const string CorePath = "/api/products/24/comments";
    private const string IdentityPath = "/api/auth/login";
    private const string CatalogPath = "/api/products";

    private WebApplicationFactory<Program> WithDns(FakeDns dns) => factory.WithWebHostBuilder(b =>
    {
        b.UseSetting("Gateway:DnsDiscovery", "true");
        foreach (var name in new[] { "core", "identity", "catalog", "inventory" })
            b.UseSetting($"Yarp:Clusters:{name}:Destinations:{name}-1:Address", $"http://{name}:8080/");
        b.ConfigureTestServices(s =>
        {
            s.AddSingleton<HostLookup>(dns.LookupAsync);
            s.AddSingleton(new DnsDiscoveryOptions
            {
                RefreshPeriod = TimeSpan.FromMilliseconds(200),
                RetryPeriod = TimeSpan.FromMilliseconds(100),
            });
        });
    });

    private static async Task<string> DestinationAsync(HttpClient client, string path) =>
        (await client.GetAsync(path)).Headers.GetValues("X-Test-Destination").Single();

    /// <summary>Đợi Gateway chuyển đúng địa chỉ; 10 giây dư cho máy chậm mà vẫn xa mốc 5 phút của lỗi cũ.</summary>
    private static async Task AssertBecomesAsync(HttpClient client, string path, string expected)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        string actual;
        while ((actual = await DestinationAsync(client, path)) != expected && DateTime.UtcNow < deadline)
            await Task.Delay(50);
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// Sự cố 13/12/2026: thay container Core và Identity, hai bên đổi IP cho nhau, một lần tra rơi đúng lúc tên "core" chưa có.
    /// Bản cũ giữ IP cũ 5 phút → yêu cầu của Core sang Identity và ngược lại.
    /// </summary>
    [Fact]
    public async Task ContainersReplaced_AddressesSwapped_GatewayRecoversByItself()
    {
        var dns = new FakeDns
        {
            ["core"] = ["172.18.0.6"], ["identity"] = ["172.18.0.5"], ["catalog"] = ["172.18.0.10"], ["inventory"] = ["172.18.0.4"],
        };
        using var gateway = WithDns(dns);
        var client = gateway.CreateClient();
        Assert.Equal("172.18.0.6:8080", await DestinationAsync(client, CorePath));
        Assert.Equal("172.18.0.5:8080", await DestinationAsync(client, IdentityPath));

        // Core đang bị thay (mất tên), Identity bản mới nhận luôn IP cũ của Core.
        dns.Remove("core");
        dns["identity"] = ["172.18.0.6"];
        await AssertBecomesAsync(client, IdentityPath, "172.18.0.6:8080");   // Core lỗi không chặn Identity nhận địa chỉ mới
        await AssertBecomesAsync(client, CorePath, "core:8080");             // gọi theo tên, không gửi nhầm sang Identity
        Assert.Equal("172.18.0.10:8080", await DestinationAsync(client, CatalogPath));

        // Core bản mới lên, nhận IP cũ của Identity.
        dns["core"] = ["172.18.0.5"];
        await AssertBecomesAsync(client, CorePath, "172.18.0.5:8080");
        Assert.Equal("172.18.0.6:8080", await DestinationAsync(client, IdentityPath));
    }

    /// <summary>docker compose --scale catalog=3: một tên, 3 IP, chia đều; giảm còn 1 bản thì 2 bản kia bị bỏ ra.</summary>
    [Fact]
    public async Task ScaledCatalog_EveryInstanceUsedEvenly_RemovedInstancesDropped()
    {
        var dns = new FakeDns
        {
            ["core"] = ["172.18.0.6"], ["identity"] = ["172.18.0.5"], ["inventory"] = ["172.18.0.4"],
            ["catalog"] = ["172.18.0.10", "172.18.0.11", "172.18.0.12"],
        };
        using var gateway = WithDns(dns);
        var client = gateway.CreateClient();

        var hits = new List<string>();
        for (var i = 0; i < 30; i++)
            hits.Add(await DestinationAsync(client, CatalogPath));

        var perInstance = hits.GroupBy(h => h).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(["172.18.0.10:8080", "172.18.0.11:8080", "172.18.0.12:8080"], perInstance.Keys.Order());
        Assert.All(perInstance.Values, n => Assert.Equal(10, n));

        dns["catalog"] = ["172.18.0.11"];
        await Task.Delay(TimeSpan.FromSeconds(1));
        for (var i = 0; i < 6; i++)
            Assert.Equal("172.18.0.11:8080", await DestinationAsync(client, CatalogPath));
    }

    /// <summary>Gateway khởi động khi DNS chưa có tên nào (bản cũ: chết ngay lúc khởi động) — vẫn chạy rồi tự nhận địa chỉ.</summary>
    [Fact]
    public async Task StartsWithoutDns_ThenPicksUpAddresses()
    {
        var dns = new FakeDns();
        using var gateway = WithDns(dns);
        var client = gateway.CreateClient();
        Assert.Equal("core:8080", await DestinationAsync(client, CorePath));

        dns["core"] = ["172.18.0.6"];
        await AssertBecomesAsync(client, CorePath, "172.18.0.6:8080");
    }
}
