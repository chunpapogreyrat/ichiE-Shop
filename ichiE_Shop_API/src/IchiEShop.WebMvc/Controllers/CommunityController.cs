using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class CommunityController : Controller
{
    private readonly ApiClient _api;
    public CommunityController(ApiClient api) => _api = api;

    public async Task<IActionResult> Index()
    {
        var posts = await _api.GetAsync<List<BlogPostDto>>("api/blog") ?? new List<BlogPostDto>();
        ViewBag.Items = await _api.GetAsync<List<ConsignmentItemDto>>("api/consignment") ?? new List<ConsignmentItemDto>();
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
        return View(post);
    }
}
