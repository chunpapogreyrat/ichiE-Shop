using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using IchiEShop.Caching.Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace IchiEShop.Caching;

public class DataCached : IDataCached
{
    private readonly IMemoryCache _memoryCache;
    private static readonly ConcurrentDictionary<string, bool> _allKeys = new();
    private static CancellationTokenSource _cancellationTokenSource = new();

    public DataCached(IMemoryCache memoryCache) => _memoryCache = memoryCache;

    public T Get<T>(string key, Func<T> acquire, int? cacheTime = null)
    {
        if (_memoryCache.TryGetValue(key, out T? value))
            return value!;

        var result = acquire();
        if ((cacheTime ?? CachingDefaults.CacheTime) > 0)
            Set(key, result, cacheTime ?? CachingDefaults.CacheTime);
        return result;
    }

    public T Get<T>(string key)
        => _memoryCache.TryGetValue(key, out T? value) ? value! : default!;

    public object Get(string key)
        => _memoryCache.TryGetValue(key, out object? value) ? value! : null!;

    public IList<string> GetKeys()
        => _allKeys.Where(p => p.Value).Select(p => p.Key).ToList();

    public IList<T> GetValues<T>(string pattern)
    {
        var values = new List<T>();
        var regex = new Regex(pattern, RegexOptions.Singleline | RegexOptions.Compiled | RegexOptions.IgnoreCase);
        var matchedKeys = _allKeys.Where(p => p.Value).Select(p => p.Key).Where(k => regex.IsMatch(k)).ToList();
        foreach (var key in matchedKeys)
        {
            if (_memoryCache.TryGetValue(key, out T? value) && value is not null)
                values.Add(value);
        }
        return values;
    }

    public bool IsSet(string key) => _allKeys.ContainsKey(key);

    public void Set<T>(string key, T? value, int cacheTime)
    {
        if (value is null) return;
        _allKeys.TryAdd(key, true);
        var options = new MemoryCacheEntryOptions()
            .AddExpirationToken(new CancellationChangeToken(_cancellationTokenSource.Token));
        options.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(cacheTime);
        _memoryCache.Set(key, value, options);
    }

    public void Remove(string key)
    {
        _allKeys.TryRemove(key, out _);
        _memoryCache.Remove(key);
    }

    public void Clear()
    {
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
        _cancellationTokenSource = new CancellationTokenSource();
        _allKeys.Clear();
    }
}
