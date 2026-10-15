using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Kiểm duyệt đánh giá sản phẩm (Sprint C2, CNPM FR-08) — ẩn đánh giá spam/không phù hợp, hiện lại khi cần.</summary>
public class ReviewsController : AdminBaseController
{
    public static readonly (string Value, string Label)[] StatusOptions = { ("Approved", "Đang hiện"), ("Hidden", "Đã ẩn") };

    private readonly ApiClient _api;
    public ReviewsController(ApiClient api) => _api = api;

    private static string Query(int page, int pageSize, string? status, string? search, int? rating)
    {
        var qs = $"api/reviews/admin?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(status)) qs += $"&status={Uri.EscapeDataString(status)}";
        if (!string.IsNullOrWhiteSpace(search)) qs += $"&search={Uri.EscapeDataString(search.Trim())}";
        if (rating is >= 1 and <= 5) qs += $"&rating={rating}";
        return qs;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null, string? search = null, int? rating = null)
    {
        var paged = await _api.GetAsync<PagedResult<ReviewAdminDto>>(Query(page, 20, status, search, rating)) ?? new();
        ViewBag.StatusOptions = StatusOptions;
        ViewBag.Status = status;
        ViewBag.Search = search;
        ViewBag.Rating = rating;
        return View(paged);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, string status, string? returnUrl)
    {
        var (ok, _, error) = await _api.PutAsync<ReviewAdminDto>($"api/reviews/{id}/status", new { status });
        TempData[ok ? "Success" : "Error"] = ok ? (status == "Hidden" ? "Đã ẩn đánh giá." : "Đã hiện lại đánh giá.") : (error ?? "Không cập nhật được.");
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export(string? status = null, string? search = null, int? rating = null)
    {
        var all = new List<ReviewAdminDto>();
        for (var page = 1; page <= 200; page++)
        {
            var paged = await _api.GetAsync<PagedResult<ReviewAdminDto>>(Query(page, 100, status, search, rating));
            if (paged is null || paged.Items.Count == 0) break;
            all.AddRange(paged.Items);
            if (page >= paged.TotalPages) break;
        }
        return AdminExport.Csv(this, "danh-gia",
            new[] { "Sản phẩm", "Người đánh giá", "Số sao", "Nội dung", "Trạng thái", "Ngày" },
            all.Select(r => new object?[] { r.ProductName, r.AuthorName, r.Rating, r.Content, r.Status == "Hidden" ? "Đã ẩn" : "Đang hiện", IchiEShop.WebMvc.Helpers.VnTime.Format(r.CreatedAt) }));
    }
}
