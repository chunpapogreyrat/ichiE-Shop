using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class CommunityController : Controller
{
    private readonly ApiClient _api;
    public CommunityController(ApiClient api) => _api = api;

    // Tra slug sản phẩm gốc của hàng ký gửi -> Id thật để link đúng /Products/Detail (API chỉ có lookup theo Id)
    private async Task<Dictionary<string, int>> BuildSlugToProductIdAsync()
    {
        var paged = await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=100");
        return (paged?.Items ?? new List<ProductDto>())
            .Where(p => !string.IsNullOrEmpty(p.Slug))
            .GroupBy(p => p.Slug, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IActionResult> Index()
    {
        var posts = await _api.GetAsync<List<BlogPostDto>>("api/blog") ?? new List<BlogPostDto>();
        var categories = await _api.GetAsync<List<BlogCategoryDto>>("api/blog/categories") ?? new List<BlogCategoryDto>();
        var items = await _api.GetAsync<List<ConsignmentItemDto>>("api/consignment") ?? new List<ConsignmentItemDto>();

        ViewBag.Categories = categories.ToDictionary(c => c.Id, c => c);
        ViewBag.UsedItems = items;
        ViewBag.SlugToProductId = await BuildSlugToProductIdAsync();
        return View(posts);
    }

    [HttpGet("Community/Post/{slug}")]
    [HttpGet("Community/Post")]
    public async Task<IActionResult> Post(string? slug, string? id = null)
    {
        var s = string.IsNullOrWhiteSpace(slug) ? id : slug;
        if (string.IsNullOrWhiteSpace(s)) return NotFound();

        var post = await _api.GetAsync<BlogPostDetailDto>($"api/blog/{s}");
        if (post is null) return NotFound();

        var allPosts = await _api.GetAsync<List<BlogPostDto>>("api/blog") ?? new List<BlogPostDto>();
        var categories = await _api.GetAsync<List<BlogCategoryDto>>("api/blog/categories") ?? new List<BlogCategoryDto>();
        var catLookup = categories.ToDictionary(c => c.Id, c => c);

        var vm = new BlogPostVm
        {
            Post = post,
            Category = catLookup.TryGetValue(post.BlogCategoryId, out var c) ? c : null,
            CategoryLookup = catLookup,
            Latest = allPosts.Where(p => p.Slug != post.Slug)
                .OrderByDescending(p => p.PublishedAt).Take(4).ToList(),
            Related = BuildRelated(allPosts, post),
            TopicCounts = allPosts.GroupBy(p => p.BlogCategoryId).ToDictionary(g => g.Key, g => g.Count())
        };
        return View(vm);
    }

    private static List<BlogPostDto> BuildRelated(List<BlogPostDto> all, BlogPostDetailDto current)
    {
        var sameCategory = all.Where(p => p.BlogCategoryId == current.BlogCategoryId && p.Slug != current.Slug).ToList();
        if (sameCategory.Count < 3)
        {
            foreach (var p in all)
            {
                if (sameCategory.Count >= 3) break;
                if (p.Slug != current.Slug && !sameCategory.Any(x => x.Slug == p.Slug)) sameCategory.Add(p);
            }
        }
        return sameCategory.Take(3).ToList();
    }
}
