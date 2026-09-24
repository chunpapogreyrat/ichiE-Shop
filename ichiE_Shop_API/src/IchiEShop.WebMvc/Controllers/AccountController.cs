using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

[Authorize]
public class AccountController : Controller
{
    private readonly ApiClient _api;
    public AccountController(ApiClient api) => _api = api;

    private string? FirstModelError() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();

    public async Task<IActionResult> MyOrders()
    {
        var orders = await _api.GetAsync<List<OrderSummaryDto>>("api/orders/mine") ?? new List<OrderSummaryDto>();
        return View(orders);
    }

    public async Task<IActionResult> Profile()
    {
        var me = await _api.GetAsync<AuthResponseDto>("api/auth/me");
        if (me is null) return RedirectToAction("Login", "Auth");
        var orders = await _api.GetAsync<List<OrderSummaryDto>>("api/orders/mine") ?? new List<OrderSummaryDto>();

        var vm = new ProfileVm
        {
            Me = me,
            Orders = orders.OrderByDescending(o => o.CreatedAt).ToList(),
            TotalOrders = orders.Count,
            ShippingOrders = orders.Count(o => o.OrderStatus == "Delivering"),
            CompletedOrders = orders.Count(o => o.OrderStatus == "Completed")
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(UpdateProfileVm vm)
    {
        if (!ModelState.IsValid)
            return Json(new { success = false, message = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin." });

        DateTime? dob = null;
        if (!string.IsNullOrWhiteSpace(vm.DateOfBirth) && DateTime.TryParse(vm.DateOfBirth, out var parsed))
            dob = DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
        bool? gender = vm.Gender switch { "male" => true, "female" => false, _ => null };

        var (ok, _, error) = await _api.PutAsync<AuthResponseDto>("api/auth/me", new
        {
            fullName = vm.FullName,
            phone = vm.Phone,
            dateOfBirth = dob,
            gender
        });
        if (!ok) return Json(new { success = false, message = error ?? "Cập nhật thất bại." });
        return Json(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordVm vm)
    {
        if (!ModelState.IsValid)
            return Json(new { success = false, message = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin." });

        var (ok, _, error) = await _api.PostAsync<object>("api/auth/change-password", new
        {
            currentPassword = vm.CurrentPassword,
            newPassword = vm.NewPassword
        });
        if (!ok) return Json(new { success = false, message = error ?? "Đổi mật khẩu thất bại." });
        return Json(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(string code, string? reason)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Json(new { success = false, message = "Thiếu mã đơn hàng." });

        var (ok, _, error) = await _api.PutAsync<OrderDto>($"api/orders/{Uri.EscapeDataString(code)}/cancel", new { reason });
        if (!ok) return Json(new { success = false, message = error ?? "Không hủy được đơn hàng." });
        return Json(new { success = true });
    }

    public async Task<IActionResult> OrderDetail(string? code, string? id = null)
    {
        var actualCode = !string.IsNullOrWhiteSpace(code) ? code : id;
        if (string.IsNullOrWhiteSpace(actualCode)) return NotFound();
        var order = await _api.GetAsync<OrderDto>($"api/orders/{actualCode}");
        if (order is null) return NotFound();
        return View(order);
    }
}
