using System.Globalization;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class ProductsController : Controller
{
    // Số sản phẩm/trang — 12 (bố cục kiểu Shopee có cột lọc cao bên trái nên lưới cần dài hơn 6 của thiết kế gốc); lọc/sắp/phân trang chạy ở API.
    private const int PageSize = 12;

    private readonly ApiClient _api;
    public ProductsController(ApiClient api) => _api = api;

    public async Task<IActionResult> Index(ProductFilterVm q)
    {
        var (paged, cats) = await LoadAsync(q);
        ViewBag.Categories = cats;
        ViewBag.Brands = (await _api.GetAsync<List<BrandDto>>("api/brands") ?? new List<BrandDto>()).Where(b => b.IsActive).ToList();   // tạm ẩn ở admin (C1) thì không hiện ở bộ lọc
        ViewBag.SeriesList = (await _api.GetAsync<List<SeriesDto>>("api/series") ?? new List<SeriesDto>()).Where(x => x.IsActive).ToList();
        ViewBag.Facets = await _api.GetAsync<ProductFacetsDto>("api/products/facets") ?? new ProductFacetsDto();
        ViewBag.Filter = q;
        ViewData["Categories"] = cats;
        return View(paged);
    }

    // AJAX: chỉ trả lại lưới sản phẩm + phân trang (giữ cảm giác lọc tức thì như thiết kế gốc, nhưng dữ liệu/phân trang
    // giờ tính thật trên server thay vì tải 100 sản phẩm rồi ẩn/hiện bằng JS — xem docs/ban-giao-ui-mvc.md §4, R10).
    [HttpGet]
    public async Task<IActionResult> Grid(ProductFilterVm q)
    {
        var (paged, cats) = await LoadAsync(q);
        ViewData["Categories"] = cats;
        return PartialView("_ProductGrid", paged);
    }

    private async Task<(PagedResult<ProductDto> Paged, List<CategoryDto> Categories)> LoadAsync(ProductFilterVm q)
    {
        var cats = await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new List<CategoryDto>();

        var qs = System.Web.HttpUtility.ParseQueryString(string.Empty);
        qs["page"] = Math.Max(q.Page, 1).ToString();
        qs["pageSize"] = PageSize.ToString();
        qs["sort"] = MapSort(q.Sort);

        if (!string.IsNullOrWhiteSpace(q.Category) && q.Category != "all")
        {
            var cat = cats.FirstOrDefault(c => string.Equals(c.Slug, q.Category, StringComparison.OrdinalIgnoreCase));
            if (cat is not null) qs["categoryId"] = cat.Id.ToString();
        }
        if (!string.IsNullOrWhiteSpace(q.Search)) qs["search"] = q.Search.Trim();
        if (!string.IsNullOrWhiteSpace(q.Grade) && q.Grade != "all") qs["grade"] = q.Grade;
        if (!string.IsNullOrWhiteSpace(q.Scale) && q.Scale != "all") qs["scale"] = q.Scale;
        if (q.BrandId is int brandId) qs["brandId"] = brandId.ToString();
        if (q.SeriesId is int seriesId) qs["seriesId"] = seriesId.ToString();
        if (!string.IsNullOrWhiteSpace(q.Status) && q.Status != "all") qs["status"] = q.Status;

        // Khoảng giá tự nhập (ô Từ–Đến) được ưu tiên; không có thì mới dùng 3 khoảng cố định của liên kết cũ (?price=under-500…).
        var (min, max) = q.MinPrice.HasValue || q.MaxPrice.HasValue ? (q.MinPrice, q.MaxPrice) : PriceBucket(q.Price);
        if (q.MinRating is decimal minRating) qs["minRating"] = minRating.ToString(CultureInfo.InvariantCulture);
        if (min is decimal mn) qs["minPrice"] = mn.ToString(CultureInfo.InvariantCulture);
        if (max is decimal mx) qs["maxPrice"] = mx.ToString(CultureInfo.InvariantCulture);

        var paged = await _api.GetAsync<PagedResult<ProductDto>>($"api/products?{qs}") ?? new PagedResult<ProductDto>();

        // Số trang lớn hơn trang cuối (?page=999, liên kết cũ) → hiện trang cuối thay vì lưới trống.
        var lastPage = (int)Math.Ceiling(paged.TotalItems / (double)PageSize);
        if (lastPage > 0 && paged.Page > lastPage)
        {
            qs["page"] = lastPage.ToString();
            paged = await _api.GetAsync<PagedResult<ProductDto>>($"api/products?{qs}") ?? paged;
        }
        return (paged, cats);
    }

    // Chuyển nhãn sort của giao diện (gạch nối, giữ nguyên từ products.html) sang tham số API (gạch dưới).
    private static string MapSort(string? sort) => sort switch
    {
        "price-asc"  => "price_asc",
        "price-desc" => "price_desc",
        "rating"     => "rating",
        "bestseller" => "bestseller",
        _            => "newest"
    };

    // 3 khoảng giá cố định của thiết kế gốc (#productPrice) — quy sang minPrice/maxPrice cho API.
    private static (decimal? Min, decimal? Max) PriceBucket(string? price) => price switch
    {
        "under-500" => (null, 499_999m),
        "500-1500"  => (500_000m, 1_500_000m),
        "over-1500" => (1_500_001m, null),
        _           => (null, null)
    };

    public async Task<IActionResult> Detail(int id)
    {
        var product = await _api.GetDetailWithUsedAsync(id);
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
            Comments = await LoadCommentsAsync(id, 1),
            Related = related,
            IsAuthenticated = isAuthenticated,
            ReviewEligibility = isAuthenticated
                ? await _api.GetAsync<ReviewEligibilityDto>($"api/products/{id}/reviews/eligibility")
                : null
        };

        return View(vm);
    }

    // ---- Bình luận / hỏi đáp (ai đăng nhập cũng viết được, khác với đánh giá sao chỉ dành cho khách đã mua) ----

    private bool IsAjax() =>
        string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

    private async Task<ProductCommentsVm> LoadCommentsAsync(int productId, int page) => new()
    {
        ProductId = productId,
        IsAuthenticated = User.Identity?.IsAuthenticated == true,
        Comments = await _api.GetAsync<PagedResult<ProductCommentDto>>($"api/products/{productId}/comments?page={Math.Max(page, 1)}&pageSize=10") ?? new()
    };

    // AJAX: một trang bình luận (nút "Xem thêm", và tải lại danh sách sau khi gửi / xóa).
    [HttpGet]
    public async Task<IActionResult> Comments(int id, int page = 1) => PartialView("_ProductComments", await LoadCommentsAsync(id, page));

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(RateLimits.PublicForms)]
    public async Task<IActionResult> AddComment(int productId, string? content, int? parentId = null)
    {
        if (User.Identity?.IsAuthenticated != true) return LoginForComment(productId);
        var (ok, sent, error) = await _api.PostAsync<ProductCommentDto>($"api/products/{productId}/comments", new { content = content?.Trim() ?? "", parentId });
        var done = parentId is null ? "Đã đăng bình luận." : "Đã gửi trả lời." + ProductCommentsVm.NotifiedText(sent);
        return await CommentResultAsync(productId, ok, ok ? done : error);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComment(int productId, int id)
    {
        if (User.Identity?.IsAuthenticated != true) return LoginForComment(productId);
        var (ok, error) = await _api.DeleteAsync($"api/products/{productId}/comments/{id}");
        return await CommentResultAsync(productId, ok, ok ? "Đã xóa bình luận." : error);
    }

    private static string CommentsUrl(int productId) => $"/Products/Detail?id={productId}#binh-luan";

    private IActionResult LoginForComment(int productId) => IsAjax()
        ? Unauthorized(new { success = false, needLogin = true, message = "Bạn đăng nhập để bình luận nhé." })
        : Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(CommentsUrl(productId))}");

    private async Task<IActionResult> CommentResultAsync(int productId, bool ok, string? message)
    {
        if (IsAjax())
            return Json(new { success = ok, message, total = ok ? (await LoadCommentsAsync(productId, 1)).Comments.TotalItems : (int?)null });
        TempData[ok ? "CommentSuccess" : "CommentError"] = message;   // trình duyệt tắt JS: gửi form thường rồi quay lại tab bình luận
        return Redirect(CommentsUrl(productId));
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
