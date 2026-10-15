using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class ConsignmentController : AdminBaseController
{
    private readonly ApiClient _api;

    public static readonly (string Value, string Label)[] StatusOptions =
    {
        ("PendingPricing", "Chờ định giá"),
        ("Selling", "Đang bán"),
        ("Sold", "Đã bán"),
        ("Rejected", "Từ chối")
    };

    public ConsignmentController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null, string? search = null)
    {
        var qs = $"api/consignment/admin?page={page}&pageSize=20";
        if (!string.IsNullOrWhiteSpace(status))
            qs += $"&status={Uri.EscapeDataString(status)}";
        if (!string.IsNullOrWhiteSpace(search))
            qs += $"&search={Uri.EscapeDataString(search)}";

        var paged = await _api.GetAsync<PagedResult<ConsignmentAdminDto>>(qs) ?? new();
        ViewBag.Status = status;
        ViewBag.Search = search;
        ViewBag.StatusOptions = StatusOptions;
        return View(paged);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int id)
    {
        var item = await _api.GetAsync<ConsignmentAdminDto>($"api/consignment/admin/{id}");
        if (item is null) return NotFound();

        ViewBag.StatusOptions = StatusOptions;
        var products = await _api.GetAsync<IchiEShop.Application.DTOs.Common.PagedResult<ProductDto>>("api/products?pageSize=100&sort=name");
        ViewBag.Products = products?.Items.OrderBy(p => p.Name).ToList() ?? new List<ProductDto>();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPricing(int id, decimal usedPrice, string? baseProductSlug)
    {
        var (ok, _, error) = await _api.PutAsync<ConsignmentAdminDto>($"api/consignment/{id}/pricing", new { usedPrice, baseProductSlug = baseProductSlug ?? "" });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã định giá & mở bán." : (error ?? "Không định giá được.");
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        var (ok, _, error) = await _api.PutAsync<ConsignmentAdminDto>($"api/consignment/{id}/status", new { status });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã cập nhật trạng thái." : (error ?? "Không cập nhật được.");
        return RedirectToAction(nameof(Detail), new { id });
    }


    [HttpGet]
    public async Task<IActionResult> Export(string? status = null, string? search = null)
    {
        var items = await AdminExport.FetchAllAsync<ConsignmentAdminDto>(_api,
            AdminExport.Url("api/consignment/admin", ("status", status), ("search", search)));
        string statusLabel(string s) => StatusOptions.FirstOrDefault(o => o.Value == s).Label ?? s;

        return AdminExport.Csv(this, "hang-2nd",
            new[] { "Sản phẩm", "Tình trạng", "Giá gốc (đ)", "Giá 2nd (đ)", "Người bán", "Liên hệ", "Ngày gửi", "Trạng thái" },
            items.Select(i => new object?[]
            {
                i.Name, i.ConditionLabel ?? i.Condition, i.OriginalPrice, i.UsedPrice, i.SellerName, i.SellerContact,
                IchiEShop.WebMvc.Helpers.VnTime.ToVn(i.CreatedAt), statusLabel(i.Status)
            }));
    }
}
