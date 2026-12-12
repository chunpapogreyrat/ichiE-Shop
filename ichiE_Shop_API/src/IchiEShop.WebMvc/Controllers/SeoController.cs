using System.Xml.Linq;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

/// <summary>robots.txt và sitemap.xml cho máy tìm kiếm. Địa chỉ dựng theo tên miền của request nên chạy đúng ở mọi nơi triển khai.</summary>
public class SeoController : Controller
{
    private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

    private readonly ApiClient _api;
    private readonly NavDataService _nav;

    public SeoController(ApiClient api, NavDataService nav)
    {
        _api = api;
        _nav = nav;
    }

    private string BaseUrl => $"{Request.Scheme}://{Request.Host}";

    [HttpGet("/robots.txt")]
    public IActionResult Robots() => Content(string.Join('\n',
        "User-agent: *",
        "Disallow: /Admin",
        "Disallow: /Account",
        "Disallow: /Auth",
        "Disallow: /Cart",
        "Disallow: /Checkout",
        "Disallow: /Products/Grid",
        "",
        $"Sitemap: {BaseUrl}/sitemap.xml",
        ""), "text/plain");

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap()
    {
        var paths = new List<string> { "/", "/Products", "/Community", "/Home/About", "/Home/Contact" };

        const int pageSize = 100;
        for (var page = 1; ; page++)
        {
            var products = await _api.GetAsync<PagedResult<ProductDto>>($"api/products?page={page}&pageSize={pageSize}&sort=newest");
            if (products is null || products.Items.Count == 0) break;
            paths.AddRange(products.Items.Select(p => $"/Products/Detail?id={p.Id}"));
            if (page * pageSize >= products.TotalItems) break;
        }
        paths.AddRange((await _nav.GetPublishedPagesAsync()).Select(p => $"/Page/{Uri.EscapeDataString(p.Slug)}"));

        var doc = new XElement(Ns + "urlset", paths.Select(p => new XElement(Ns + "url", new XElement(Ns + "loc", BaseUrl + p))));
        return Content("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" + doc, "application/xml; charset=utf-8");
    }
}
