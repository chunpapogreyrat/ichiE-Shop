using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class ProductsController : Controller
{
    private readonly ApiClient _api;
    public ProductsController(ApiClient api) => _api = api;

    public async Task<IActionResult> Index(string? category = null, string? search = null, string? grade = null)
    {
        // Lấy toàn bộ sản phẩm rồi lọc/sắp xếp/phân trang client-side y như trang tĩnh (products.html)
        var paged = await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=100&sort=newest")
                    ?? new PagedResult<ProductDto>();
        ViewBag.Categories = await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new List<CategoryDto>();
        ViewBag.InitialCategory = category;
        ViewBag.InitialGrade = grade;
        ViewBag.InitialSearch = search;
        return View(paged);
    }

    public async Task<IActionResult> Detail(int id)
    {
        var product = await _api.GetAsync<ProductDetailDto>($"api/products/{id}");
        if (product is null) return NotFound();

        var reviews = await _api.GetAsync<List<ReviewDto>>($"api/products/{id}/reviews") ?? new List<ReviewDto>();

        var sameCat = await _api.GetAsync<PagedResult<ProductDto>>($"api/products?categoryId={product.CategoryId}&pageSize=12");
        var related = (sameCat?.Items ?? new List<ProductDto>()).Where(p => p.Id != id).ToList();
        if (related.Count < 6)
        {
            var more = await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=12&sort=newest");
            foreach (var mp in (more?.Items ?? new List<ProductDto>()))
                if (mp.Id != id && related.All(r => r.Id != mp.Id)) related.Add(mp);
        }
        related = related.Take(12).ToList();

        var isAuthenticated = User.Identity?.IsAuthenticated == true;
        var vm = new ProductDetailVm
        {
            Product = product,
            Reviews = reviews,
            Related = related,
            IsAuthenticated = isAuthenticated,
            ReviewEligibility = isAuthenticated
                ? await _api.GetAsync<ReviewEligibilityDto>($"api/products/{id}/reviews/eligibility")
                : null
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int productId, int rating, string? content)
    {
        if (productId <= 0) return BadRequest();

        // Đánh giá cần tài khoản (API cũng chặn: chỉ khách đã mua & nhận hàng, mỗi sản phẩm một lần).
        if (User.Identity?.IsAuthenticated != true)
            return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString($"/Products/Detail?id={productId}")}");

        if (rating < 1 || rating > 5)
        {
            TempData["ReviewError"] = "Vui lòng chọn số sao từ 1 đến 5.";
            return RedirectToAction(nameof(Detail), new { id = productId });
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            TempData["ReviewError"] = "Vui lòng nhập nội dung đánh giá.";
            return RedirectToAction(nameof(Detail), new { id = productId });
        }

        var (ok, _, err) = await _api.PostAsync<ReviewDto>($"api/products/{productId}/reviews", new
        {
            productId,
            rating,
            content = content.Trim()
        });

        if (ok)
        {
            TempData["ReviewSuccess"] = "Cảm ơn bạn đã gửi đánh giá! Đánh giá đã được ghi nhận.";
        }
        else
        {
            TempData["ReviewError"] = err ?? "Không thể gửi đánh giá. Vui lòng thử lại sau.";
        }

        return RedirectToAction(nameof(Detail), new { id = productId });
    }
}
