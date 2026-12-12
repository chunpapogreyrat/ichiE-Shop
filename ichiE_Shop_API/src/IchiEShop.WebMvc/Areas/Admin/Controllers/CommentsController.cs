using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Bình luận sản phẩm: shop trả lời khách, ẩn bình luận không phù hợp, hiện lại khi cần.</summary>
public class CommentsController : AdminBaseController
{
    public static readonly (string Value, string Label)[] FilterOptions = { ("waiting", "Chờ shop trả lời"), ("hidden", "Có bình luận đang ẩn") };

    private readonly ApiClient _api;
    public CommentsController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? filter = null, string? search = null)
    {
        var qs = $"api/comments/admin?page={page}&pageSize=15";
        if (!string.IsNullOrWhiteSpace(filter)) qs += $"&filter={Uri.EscapeDataString(filter)}";
        if (!string.IsNullOrWhiteSpace(search)) qs += $"&search={Uri.EscapeDataString(search.Trim())}";
        ViewBag.FilterOptions = FilterOptions;
        ViewBag.Filter = filter;
        ViewBag.Search = search;
        return View(await _api.GetAsync<PagedResult<ProductCommentAdminDto>>(qs) ?? new());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int productId, int parentId, string? content, string? returnUrl)
    {
        var (ok, sent, error) = await _api.PostAsync<ProductCommentDto>($"api/products/{productId}/comments", new { content = content?.Trim() ?? "", parentId });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã gửi trả lời của shop." + ProductCommentsVm.NotifiedText(sent) : (error ?? "Chưa gửi được trả lời.");
        return Back(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, string status, string? returnUrl)
    {
        var (ok, _, error) = await _api.PutAsync<object>($"api/comments/{id}/status", new { status });
        TempData[ok ? "Success" : "Error"] = ok ? (status == "Hidden" ? "Đã ẩn bình luận." : "Đã hiện lại bình luận.") : (error ?? "Không cập nhật được.");
        return Back(returnUrl);
    }

    private IActionResult Back(string? returnUrl) => Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction(nameof(Index));
}
