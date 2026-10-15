using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class ContactController : AdminBaseController
{
    private readonly ApiClient _api;

    public static readonly (string Value, string Label)[] StatusOptions =
    {
        ("New", "Mới"),
        ("Processing", "Đang xử lý"),
        ("Resolved", "Đã xử lý")
    };

    public ContactController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null, string? search = null)
    {
        var qs = $"api/contact/admin?page={page}&pageSize=20";
        if (!string.IsNullOrWhiteSpace(status))
            qs += $"&status={Uri.EscapeDataString(status)}";
        if (!string.IsNullOrWhiteSpace(search))
            qs += $"&search={Uri.EscapeDataString(search)}";

        var paged = await _api.GetAsync<PagedResult<ContactRequestDto>>(qs) ?? new();
        ViewBag.Status = status;
        ViewBag.Search = search;
        ViewBag.StatusOptions = StatusOptions;
        return View(paged);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int id)
    {
        var item = await _api.GetAsync<ContactRequestDto>($"api/contact/admin/{id}");
        if (item is null) return NotFound();

        ViewBag.StatusOptions = StatusOptions;
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        var (ok, _, error) = await _api.PutAsync<ContactRequestDto>($"api/contact/{id}/status", new { status });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã cập nhật trạng thái liên hệ." : (error ?? "Không cập nhật được.");
        return RedirectToAction(nameof(Detail), new { id });
    }


    [HttpGet]
    public async Task<IActionResult> Export(string? status = null, string? search = null)
    {
        var items = await AdminExport.FetchAllAsync<ContactRequestDto>(_api,
            AdminExport.Url("api/contact/admin", ("status", status), ("search", search)));
        string statusLabel(string s) => StatusOptions.FirstOrDefault(o => o.Value == s).Label ?? s;

        return AdminExport.Csv(this, "lien-he",
            new[] { "Mã", "Người gửi", "Email", "Số điện thoại", "Chủ đề", "Nội dung", "Ngày gửi", "Trạng thái", "Ngày xử lý" },
            items.Select(c => new object?[]
            {
                c.Code, c.FullName, c.Email, c.Phone, c.Subject, c.Message, IchiEShop.WebMvc.Helpers.VnTime.ToVn(c.CreatedAt), statusLabel(c.Status), c.ResolvedAt.HasValue ? IchiEShop.WebMvc.Helpers.VnTime.ToVn(c.ResolvedAt.Value) : null
            }));
    }
}
