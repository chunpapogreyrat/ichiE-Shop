using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.Primitives;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.ServiceDiscovery;

namespace IchiEShop.Gateway;

/// <summary>Tra một tên máy ra các địa chỉ IPv4. Tách riêng để test giả lập được DNS lỗi / đổi IP.</summary>
public delegate Task<IPAddress[]> HostLookup(string hostName, CancellationToken cancellationToken);

/// <summary>Nhịp làm việc của <see cref="ResilientDnsDestinationResolver"/>.</summary>
public sealed record DnsDiscoveryOptions
{
    /// <summary>Mọi tên đều phân giải được: bao lâu tra lại một lần (nhận ra bản mới bật lên / bản tắt đi / đổi IP).</summary>
    public TimeSpan RefreshPeriod { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Có tên phân giải lỗi (container đang bị thay): tra lại sớm để hồi phục trong vài giây.</summary>
    public TimeSpan RetryPeriod { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>Một lần tra quá lâu thì coi là lỗi — YARP đợi đủ mọi cluster rồi mới áp dụng địa chỉ mới.</summary>
    public TimeSpan LookupTimeout { get; init; } = TimeSpan.FromSeconds(2);
}

/// <summary>
/// Tách địa chỉ theo TÊN service của Docker ("http://catalog:8080/") thành mọi IP đứng sau tên đó, giống bộ phân giải DNS có
/// sẵn của YARP (<c>AddDnsDestinationResolver</c>) nhưng KHÔNG bao giờ ném lỗi khi một tên chưa phân giải được.
/// <para>
/// Bộ có sẵn ném lỗi thì YARP bỏ cả lượt nạp cấu hình (mọi cluster) và 5 phút sau mới thử lại (YARP 2.3, không cấu hình
/// được). Docker cấp lại IP vừa trả cho container khác, nên trong 5 phút đó Gateway gửi yêu cầu của Core sang Identity và
/// ngược lại dù mọi container đều "healthy". Ở đây tên lỗi được giữ nguyên dạng tên — HttpClient tự phân giải lúc gọi, không
/// dùng IP cũ — và tra lại sau <see cref="DnsDiscoveryOptions.RetryPeriod"/>; các tên khác vẫn nhận địa chỉ mới.
/// </para>
/// </summary>
public sealed class ResilientDnsDestinationResolver(
    HostLookup lookup, DnsDiscoveryOptions options, ILogger<ResilientDnsDestinationResolver> logger) : IDestinationResolver
{
    /// <summary>Các tên đang lỗi — chỉ ghi log lúc bắt đầu lỗi và lúc hồi phục, không ghi mỗi lần thử lại.</summary>
    private readonly ConcurrentDictionary<string, byte> _failing = new(StringComparer.OrdinalIgnoreCase);

    public async ValueTask<ResolvedDestinationCollection> ResolveDestinationsAsync(
        IReadOnlyDictionary<string, DestinationConfig> destinations, CancellationToken cancellationToken)
    {
        var resolved = await Task.WhenAll(destinations.Select(async d =>
            (Name: d.Key, Config: d.Value, Addresses: await LookupAsync(new Uri(d.Value.Address).DnsSafeHost, cancellationToken))));

        var results = new Dictionary<string, DestinationConfig>();
        foreach (var (name, config, addresses) in resolved)
        {
            if (addresses.Length == 0)
                results[name] = config;
            foreach (var ip in addresses)
                results[$"{name}[{ip}]"] = WithAddress(config, ip);
        }

        var period = resolved.Any(r => r.Addresses.Length == 0) ? options.RetryPeriod : options.RefreshPeriod;
        return new ResolvedDestinationCollection(results, new CancellationChangeToken(new CancellationTokenSource(period).Token));
    }

    /// <summary>Mảng rỗng = chưa phân giải được (lỗi DNS, quá giờ, hoặc tên không có IPv4 nào).</summary>
    private async Task<IPAddress[]> LookupAsync(string hostName, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.LookupTimeout);
        var reason = "không có địa chỉ IPv4";
        try
        {
            // WaitAsync: trên Linux lời gọi getaddrinfo đã bắt đầu thì không hủy được, chỉ có thể thôi đợi.
            var addresses = await lookup(hostName, timeout.Token).WaitAsync(timeout.Token);
            if (addresses.Length > 0)
            {
                if (_failing.TryRemove(hostName, out _))
                    logger.LogInformation("Phân giải lại được tên {Host}: {Addresses}.", hostName, string.Join(", ", addresses.AsEnumerable()));
                return addresses;
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            reason = ex is OperationCanceledException ? $"DNS không trả lời trong {options.LookupTimeout.TotalSeconds} giây" : ex.Message;
        }

        if (_failing.TryAdd(hostName, 0))
            logger.LogWarning("Chưa phân giải được tên {Host} ({Reason}) — tạm chuyển tiếp theo tên, thử lại mỗi {Seconds} giây.",
                hostName, reason, options.RetryPeriod.TotalSeconds);
        return [];
    }

    /// <summary>Thay tên bằng IP trong địa chỉ chuyển tiếp và địa chỉ kiểm sức khỏe; header Host vẫn là tên gốc.</summary>
    private static DestinationConfig WithAddress(DestinationConfig config, IPAddress ip) => config with
    {
        Host = config.Host is { Length: > 0 } host ? host : new Uri(config.Address).Authority,
        Address = ReplaceHost(config.Address, ip),
        Health = config.Health is { Length: > 0 } health ? ReplaceHost(health, ip) : config.Health,
    };

    private static string ReplaceHost(string address, IPAddress ip) =>
        new UriBuilder(address) { Host = ip.ToString() }.Uri.ToString();
}
