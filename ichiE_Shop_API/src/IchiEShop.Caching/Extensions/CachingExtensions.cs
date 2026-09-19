using IchiEShop.Caching.Common;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Caching.Extensions;

public static class CachingExtensions
{
    public static IServiceCollection AddCacheServices(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddScoped<IDataCached, DataCached>();
        return services;
    }

    public static string GetKey<T>(this IDataCached dataCached, T? entity,
        Func<T, object> acquire) where T : class
        => string.Format(CachingDefaults.CacheKey, typeof(T).Name, acquire(entity!));
}
