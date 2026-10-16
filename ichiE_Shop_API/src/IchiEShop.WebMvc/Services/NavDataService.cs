using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using Microsoft.Extensions.Caching.Memory;

namespace IchiEShop.WebMvc.Services;

/// <summary>
/// Dữ liệu cho các khối chrome dùng chung trên MỌI trang (vd. Best Seller ở nav-rail).
/// Cache ngắn hạn để tránh gọi API lặp lại ở mỗi lần render _Layout.
/// </summary>
public class NavDataService
{
    private const string BestSellersCacheKey = "nav.bestsellers";
    private const string FooterPagesCacheKey = "nav.footer-pages";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    private readonly ApiClient _api;
    private readonly IMemoryCache _cache;

    public NavDataService(ApiClient api, IMemoryCache cache)
    {
        _api = api;
        _cache = cache;
    }

    public async Task<List<ProductDto>> GetBestSellersAsync(int take = 3)   // 3 thôi để mục Tài khoản cuối thanh bên luôn nằm trong màn hình
    {
        if (_cache.TryGetValue(BestSellersCacheKey, out List<ProductDto>? cached) && cached is not null)
            return cached;

        var paged = await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=100");
        var items = (paged?.Items ?? new List<ProductDto>())
            .OrderByDescending(p => p.SoldCount)
            .Take(take)
            .ToList();

        _cache.Set(BestSellersCacheKey, items, CacheDuration);
        return items;
    }

    /// <summary>Trang tĩnh đang bật (không kèm nội dung) — cột "Chính sách" ở chân trang và mục "Trang khác".
    /// Admin lưu/xóa trang thì gọi <see cref="InvalidateFooterPages"/> để link đổi ngay, không phải chờ hết cache.</summary>
    public async Task<List<StaticPageDto>> GetPublishedPagesAsync()
    {
        if (_cache.TryGetValue(FooterPagesCacheKey, out List<StaticPageDto>? cached) && cached is not null)
            return cached;

        var pages = await _api.GetAsync<List<StaticPageDto>>("api/pages") ?? new List<StaticPageDto>();
        if (pages.Count > 0) _cache.Set(FooterPagesCacheKey, pages, CacheDuration);   // API lỗi thì không cache danh sách rỗng
        return pages;
    }

    public void InvalidateFooterPages() => _cache.Remove(FooterPagesCacheKey);
}
