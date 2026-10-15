using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class BlogController : AdminBaseController
{
    private readonly ApiClient _api;

    public static readonly (string Value, string Label)[] StatusOptions =
    {
        ("Draft", "Nháp"),
        ("Pending", "Chờ duyệt"),
        ("Published", "Đã đăng"),
        ("Rejected", "Từ chối")
    };

    public static readonly (string Value, string Label)[] SourceOptions =
    {
        ("Team", "Đội ngũ"),
        ("Community", "Cộng đồng")
    };

    public BlogController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null, string? source = null, string? search = null)
    {
        var qs = $"api/blog/admin?page={page}&pageSize=20";
        if (!string.IsNullOrWhiteSpace(status))
            qs += $"&status={Uri.EscapeDataString(status)}";
        if (!string.IsNullOrWhiteSpace(source))
            qs += $"&source={Uri.EscapeDataString(source)}";
        if (!string.IsNullOrWhiteSpace(search))
            qs += $"&search={Uri.EscapeDataString(search)}";

        var paged = await _api.GetAsync<PagedResult<BlogAdminListDto>>(qs) ?? new();
        ViewBag.Status = status;
        ViewBag.Source = source;
        ViewBag.Search = search;
        ViewBag.StatusOptions = StatusOptions;
        ViewBag.SourceOptions = SourceOptions;
        return View(paged);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int id)
    {
        var post = await _api.GetAsync<BlogAdminDetailDto>($"api/blog/admin/{id}");
        if (post is null) return NotFound();

        ViewBag.StatusOptions = StatusOptions;
        return View(post);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        var (ok, _, error) = await _api.PutAsync<BlogAdminDetailDto>($"api/blog/{id}/status", new { status });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã cập nhật trạng thái bài viết." : (error ?? "Không cập nhật được.");
        return RedirectToAction(nameof(Detail), new { id });
    }


    [HttpGet]
    public async Task<IActionResult> Export(string? status = null, string? source = null, string? search = null)
    {
        var items = await AdminExport.FetchAllAsync<BlogAdminListDto>(_api,
            AdminExport.Url("api/blog/admin", ("status", status), ("source", source), ("search", search)));
        string statusLabel(string s) => StatusOptions.FirstOrDefault(o => o.Value == s).Label ?? s;
        string sourceLabel(string s) => SourceOptions.FirstOrDefault(o => o.Value == s).Label ?? s;

        return AdminExport.Csv(this, "bai-viet",
            new[] { "Tiêu đề", "Slug", "Chủ đề", "Nguồn", "Tác giả / người gửi", "Ngày gửi", "Lượt xem", "Trạng thái" },
            items.Select(p => new object?[]
            {
                p.Title, p.Slug, p.CategoryTitle, sourceLabel(p.Source),
                string.IsNullOrEmpty(p.SubmitterName) ? p.AuthorName : p.SubmitterName, IchiEShop.WebMvc.Helpers.VnTime.ToVn(p.CreatedAt), p.ViewCount, statusLabel(p.Status)
            }));
    }
}
