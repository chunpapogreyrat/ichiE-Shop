using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class OrdersController : AdminBaseController
{
    private static readonly (string Value, string Label)[] StatusOptions =
    {
        (OrderStatuses.Pending, "Chờ xử lý"),
        (OrderStatuses.Confirmed, "Đã xác nhận & đóng gói"),
        (OrderStatuses.Delivering, "Đang giao hàng"),
        (OrderStatuses.Completed, "Hoàn thành"),
        (OrderStatuses.Cancelled, "Đã hủy")
    };

    // Bộ lọc danh sách có thêm hai mục về tiền; không dùng cho ô đổi trạng thái đơn.
    private static readonly (string Value, string Label)[] FilterOptions =
    [
        .. StatusOptions,
        (PaymentStatuses.NeedsRefundFilter, "Cần hoàn tiền"),
        (PaymentStatuses.Refunded, "Đã hoàn tiền")
    ];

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
        ViewBag.FilterOptions = FilterOptions;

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

    // Xác nhận đã nhận tiền (Sprint B6, R8) — người xác nhận được API lấy từ token và ghi vào lịch sử đơn.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment(string code, string? note)
    {
        var (ok, _, error) = await _api.PutAsync<OrderDto>($"api/orders/{code}/payment", new { note });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xác nhận thanh toán." : (error ?? "Không xác nhận được thanh toán.");
        return RedirectToAction(nameof(Detail), new { code });
    }

    // Ghi nhận đã trả lại tiền cho đơn đã hủy (shop tự chuyển tiền ở ngoài, hệ thống chỉ lưu dấu vết).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRefunded(string code, string? note)
    {
        var (ok, _, error) = await _api.PutAsync<OrderDto>($"api/orders/{code}/refund", new { note = note ?? "" });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã ghi nhận hoàn tiền." : (error ?? "Không ghi nhận được.");
        return RedirectToAction(nameof(Detail), new { code });
    }

    [HttpGet]
    public async Task<IActionResult> Export(string? status = null, string? search = null)
    {
        var items = await AdminExport.FetchAllAsync<OrderAdminListDto>(_api,
            AdminExport.Url("api/orders", ("status", status), ("search", search)));
        string label(string s) => StatusOptions.FirstOrDefault(o => o.Value == s).Label ?? s;

        return AdminExport.Csv(this, "don-hang",
            new[] { "Mã đơn", "Người nhận", "Số điện thoại", "Số món", "Tổng tiền (đ)", "Thanh toán", "Trạng thái", "Ngày tạo" },
            items.Select(o => new object?[]
            {
                o.OrderCode, o.RecipientName, o.RecipientPhone, o.ItemCount, o.GrandTotal,
                PaymentStatuses.Label(o.OrderStatus, o.PaymentStatus), label(o.OrderStatus), IchiEShop.WebMvc.Helpers.VnTime.ToVn(o.CreatedAt)
            }));
    }
}
