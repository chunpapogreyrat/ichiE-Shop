using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class OrdersController : AdminBaseController
{
    private static readonly (string Value, string Label)[] StatusOptions =
    {
        ("Pending", "Chờ xử lý"),
        ("Confirmed", "Đã xác nhận & đóng gói"),
        ("Delivering", "Đang giao hàng"),
        ("Completed", "Hoàn thành"),
        ("Cancelled", "Đã hủy")
    };

    private readonly ApiClient _api;

    public OrdersController(ApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null, string? search = null)
    {
        var qs = $"api/orders?page={page}&pageSize=20";
        if (!string.IsNullOrWhiteSpace(status))
            qs += $"&status={Uri.EscapeDataString(status.Trim())}";
        if (!string.IsNullOrWhiteSpace(search))
            qs += $"&search={Uri.EscapeDataString(search.Trim())}";

        var paged = await _api.GetAsync<PagedResult<OrderAdminListDto>>(qs) ?? new();
        ViewBag.Status = status;
        ViewBag.Search = search;
        ViewBag.StatusOptions = StatusOptions;

        return View(paged);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(string code)
    {
        var order = await _api.GetAsync<OrderDto>($"api/orders/{code}");
        if (order is null) return NotFound();

        ViewBag.StatusOptions = StatusOptions;
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(string code, string status, string? note)
    {
        var (ok, _, error) = await _api.PutAsync<OrderDto>($"api/orders/{code}/status", new { status, note });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã cập nhật trạng thái đơn." : (error ?? "Không cập nhật được.");
        return RedirectToAction(nameof(Detail), new { code });
    }
}
