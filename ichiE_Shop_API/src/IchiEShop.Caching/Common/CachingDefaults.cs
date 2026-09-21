namespace IchiEShop.Caching.Common;

public static class CachingDefaults
{
    public static int CacheTime = 30; // phút

    // ichie.{tên entity}.id.{id}  → ichie.Product.id.1
    public static string CacheKey => "ichie.{0}.id.{1}";
    public static string AllCacheKey => "ichie.{0}.all";
    public static string CacheKeyHeader => "ichie.{0}.id";
}
