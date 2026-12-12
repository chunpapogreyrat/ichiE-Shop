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

    public async Task<IActionResult> Profile([FromServices] CookieSignInService signIn)
    {
        var me = await _api.GetAsync<AuthResponseDto>("api/auth/me");
        if (me is null) return RedirectToAction("Login", "Auth");
        await signIn.SyncAvatarAsync(me.Avatar);   // đổi ảnh ở thiết bị khác → menu trái của phiên này cũng cập nhật
        var ordersTask = _api.GetAsync<List<OrderSummaryDto>>("api/orders/mine");
        var addressesTask = _api.GetAsync<List<AddressDto>>("api/addresses");
        var wishlistTask = _api.GetAsync<List<ProductDto>>("api/wishlist");
        var vouchersTask = _api.GetAsync<List<AvailableCouponDto>>("api/coupons/available");
        await Task.WhenAll(ordersTask, addressesTask, wishlistTask, vouchersTask);

        var orders = ordersTask.Result ?? new List<OrderSummaryDto>();
        var vm = new ProfileVm
        {
            Me = me,
            Orders = orders.OrderByDescending(o => o.CreatedAt).ToList(),
            TotalOrders = orders.Count,
            ShippingOrders = orders.Count(o => o.OrderStatus == "Delivering"),
            CompletedOrders = orders.Count(o => o.OrderStatus == "Completed"),
            Addresses = addressesTask.Result ?? new(),
            Wishlist = wishlistTask.Result ?? new(),
            Vouchers = vouchersTask.Result ?? new()
        };
        return View(vm);
    }

    // ── Sổ địa chỉ ──

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAddress(AddressFormVm vm)
    {
        if (!ModelState.IsValid)
            return Json(new { success = false, message = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin." });

        var body = new
        {
            recipientName = vm.RecipientName,
            phone = vm.Phone,
            province = vm.Province,
            district = vm.District,
            ward = vm.Ward,
            addressLine = vm.AddressLine,
            isDefault = vm.IsDefault
        };
        var (ok, _, error) = vm.Id is int id
            ? await _api.PutAsync<AddressDto>($"api/addresses/{id}", body)
            : await _api.PostAsync<AddressDto>("api/addresses", body);
        if (!ok) return Json(new { success = false, message = error ?? "Không lưu được địa chỉ." });
        return Json(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefaultAddress(int id)
    {
        var (ok, _, error) = await _api.PutAsync<AddressDto>($"api/addresses/{id}/default", new { });
        return Json(new { success = ok, message = ok ? null : (error ?? "Không đặt được địa chỉ mặc định.") });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/addresses/{id}");
        return Json(new { success = ok, message = ok ? null : (error ?? "Không xóa được địa chỉ.") });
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

    // Ảnh đại diện: trang Hồ sơ cắt vuông + thu nhỏ ảnh ngay trên trình duyệt rồi gửi lên; Identity kiểm và lưu.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAvatar(IFormFile? file, [FromServices] CookieSignInService signIn)
    {
        if (file is null || file.Length == 0) return Json(new { success = false, message = "Chưa chọn ảnh." });
        var (ok, me, error) = await _api.PutFileAsync<AuthResponseDto>("api/auth/me/avatar", file);
        if (!ok || me is null) return Json(new { success = false, message = error ?? "Chưa đổi được ảnh." });
        await signIn.SyncAvatarAsync(me.Avatar);
        return Json(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAvatar([FromServices] CookieSignInService signIn)
    {
        var (ok, error) = await _api.DeleteAsync("api/auth/me/avatar");
        if (!ok) return Json(new { success = false, message = error ?? "Chưa xóa được ảnh." });
        await signIn.SyncAvatarAsync(null);
        return Json(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordVm vm, [FromServices] CookieSignInService signIn)
    {
        if (!ModelState.IsValid)
            return Json(new { success = false, message = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin." });

        var (ok, auth, error) = await _api.PostAsync<AuthResponseDto>("api/auth/change-password", new
        {
            currentPassword = vm.CurrentPassword,
            newPassword = vm.NewPassword
        });
        if (!ok) return Json(new { success = false, message = error ?? "Đổi mật khẩu thất bại." });
        if (auth?.Token is not null) await signIn.SignInAsync(auth);   // token cũ đã bị vô hiệu (đổi security stamp) → nạp token mới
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
        // Đơn chuyển khoản chưa trả: hiện mã VietQR (SePay tự xác nhận khi tiền về).
        if (string.Equals(order.PaymentMethod, "BANK", StringComparison.OrdinalIgnoreCase) && order.PaymentStatus != "Paid" && order.OrderStatus != "Cancelled")
        {
            var (ok, info, _) = await _api.PostAsync<BankTransferInfoDto>($"api/payments/bank-transfer/{Uri.EscapeDataString(order.OrderCode)}", new { });
            if (ok) ViewData["BankTransfer"] = info;
        }
        return View(order);
    }
}
