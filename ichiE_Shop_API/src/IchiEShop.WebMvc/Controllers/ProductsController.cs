using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class ProductsController : Controller
{
    private readonly ApiClient _api;
    public ProductsController(ApiClient api) => _api = api;

    public async Task<IActionResult> Index(int page = 1, int? categoryId = null, string? search = null, string? sort = null)
    {
        var qs = $"api/products?page={page}&pageSize=12";
        if (categoryId is int c) qs += $"&categoryId={c}";
        if (!string.IsNullOrWhiteSpace(search)) qs += $"&search={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(sort)) qs += $"&sort={Uri.EscapeDataString(sort)}";

        var paged = await _api.GetAsync<PagedResult<ProductDto>>(qs) ?? new PagedResult<ProductDto>();
        ViewBag.Categories = await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new List<CategoryDto>();
        ViewBag.CategoryId = categoryId;
        ViewBag.Search = search;
        ViewBag.Sort = sort;
        return View(paged);
    }

    public async Task<IActionResult> Detail(int id)
    {
        var product = await _api.GetAsync<ProductDetailDto>($"api/products/{id}");
        if (product is null) return NotFound();
        return View(product);
    }
}
