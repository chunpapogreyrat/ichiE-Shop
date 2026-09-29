using System.Security.Claims;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class CheckoutController : Controller
{
    private const string LastOrderSessionKey = "LastOrder";

    private readonly CartService _cart;
    private readonly ApiClient _api;

    public CheckoutController(CartService cart, ApiClient api)
    {
        _cart = cart;
        _api = api;
    }

    private async Task<CartVm> BuildCartAsync()
    {
        var vm = new CartVm();
        foreach (var it in _cart.GetItems())
        {
            var p = await _api.GetAsync<ProductDetailDto>($"api/products/{it.ProductId}");
            if (p is null) continue;
            vm.Lines.Add(new CartLine
            {
                ProductId = p.Id,
                Name = p.Name,
                Image = p.PrimaryImageUrl,
                Price = p.SalePrice ?? p.Price,
                OldPrice = p.OldPrice,
                ProductStatus = p.ProductStatus,
                Grade = p.Grade,
                Scale = p.Scale,
                Quantity = it.Quantity
            });
        }
        return vm;
    }

// Đọc lại tạm tính/phí ship/giảm giá/tổng — dùng chung cho GET Index và cho lần re-render khi POST Place thất bại
    // validation, để trang không hiện "0đ" sai lệch (khoảng trống trước Sprint B3: ViewBag totals không được set lại
    // khi ModelState invalid).
    private async Task<(decimal ShippingFee, decimal Discount, decimal Total, string? CouponCode)> BuildTotalsAsync(
        CartVm cart, string? couponCode, string? shippingMethod)
    {
        decimal discount = 0;
        if (!string.IsNullOrEmpty(couponCode) && cart.Subtotal > 0)
        {
            var (ok, data, _) = await _api.PostAsync<CouponValidationResult>("api/coupons/validate",
                new { code = couponCode, subtotal = cart.Subtotal });
            if (ok && data is { Valid: true }) discount = data.DiscountAmount;
            else couponCode = null; // mã không còn hợp lệ theo tạm tính hiện tại
        }

        // Phí vận chuyển theo phương thức đã chọn — cùng công thức API dùng khi đặt hàng thật (Sprint B3, vá R5).
        var shippingFee = ShippingMethods.CalculateFee(shippingMethod, cart.Subtotal);
        var total = Math.Max(cart.Subtotal + shippingFee - discount, 0);
        return (shippingFee, discount, total, couponCode);
    }

    public async Task<IActionResult> Index()
    {
        var cart = await BuildCartAsync();
        if (cart.Lines.Count == 0) return RedirectToAction("Index", "Cart");

        var (shippingFee, discount, total, couponCode) = await BuildTotalsAsync(cart, _cart.GetCouponCode(), null);

        ViewBag.Cart = cart;
        ViewBag.ShippingFee = shippingFee;
        ViewBag.Discount = discount;
        ViewBag.Total = total;

        // Khách đã đăng nhập: điền sẵn địa chỉ mặc định trong sổ địa chỉ và cho chọn nhanh địa chỉ khác.
        var addresses = new List<AddressDto>();
        var vm = new CheckoutVm { CouponCode = couponCode };
        if (User.Identity?.IsAuthenticated == true)
        {
            addresses = await _api.GetAsync<List<AddressDto>>("api/addresses") ?? new();
            var def = addresses.FirstOrDefault(a => a.IsDefault) ?? addresses.FirstOrDefault();
            if (def is not null)
            {
                vm.RecipientName = def.RecipientName;
                vm.RecipientPhone = def.Phone ?? "";
                vm.Province = def.Province;
                vm.District = def.District;
                vm.ShippingAddress = string.Join(", ", new[] { def.AddressLine, def.Ward }.Where(x => !string.IsNullOrWhiteSpace(x)));
            }
        }
        ViewBag.Addresses = addresses;

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Place(CheckoutVm vm)
    {
        var items = _cart.GetItems();
        if (items.Count == 0) return RedirectToAction("Index", "Cart");
        if (!ModelState.IsValid)
            return await ReRenderIndexAsync(vm);

        var body = new
        {
            recipientName = vm.RecipientName,
            recipientPhone = vm.RecipientPhone,
            recipientEmail = vm.RecipientEmail,
            shippingAddress = vm.ShippingAddress,
            province = vm.Province,
            district = vm.District,
            note = vm.Note,
            paymentMethod = vm.PaymentMethod,
            shippingMethod = vm.ShippingMethod,
            couponCode = vm.CouponCode,
            items = items.Select(i => new { productId = i.ProductId, quantity = i.Quantity })
        };
        var (ok, data, error) = await _api.PostAsync<OrderDto>("api/orders", body);
        if (!ok || data is null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Đặt hàng thất bại.");
            return await ReRenderIndexAsync(vm);
        }
        _cart.Clear();
        // Nhớ đơn vừa đặt (mã + SĐT người nhận) trong session để khách vãng lai xem lại trang thành công.
        HttpContext.Session.SetString(LastOrderSessionKey, $"{data.OrderCode}|{vm.RecipientPhone}");
        return RedirectToAction("Success", new { code = data.OrderCode });
    }

    // Dựng lại đúng model + ViewBag của Index (giỏ hàng, phí ship theo phương thức đã chọn, sổ địa chỉ) khi Place
    // thất bại (validation hoặc API từ chối) — tránh trang hiện "0đ" sai lệch hoặc thiếu ô chọn địa chỉ đã lưu.
    private async Task<IActionResult> ReRenderIndexAsync(CheckoutVm vm)
    {
        var cartVm = await BuildCartAsync();
        var (shippingFee, discount, total, _) = await BuildTotalsAsync(cartVm, vm.CouponCode, vm.ShippingMethod);
        ViewBag.Cart = cartVm;
        ViewBag.ShippingFee = shippingFee;
        ViewBag.Discount = discount;
        ViewBag.Total = total;
        ViewBag.Addresses = User.Identity?.IsAuthenticated == true
            ? await _api.GetAsync<List<AddressDto>>("api/addresses") ?? new()
            : new List<AddressDto>();
        return View("Index", vm);
    }

    public async Task<IActionResult> Success(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return RedirectToAction("Index", "Home");

        // API chỉ trả đơn cho chủ đơn (token) hoặc người biết SĐT người nhận — không đủ điều kiện thì API trả 404.
        // Khách vãng lai chỉ xem được đơn mình vừa đặt trong phiên này, không thể dò mã đơn của người khác.
        string? phone = null;
        var last = HttpContext.Session.GetString(LastOrderSessionKey)?.Split('|', 2);
        if (last is { Length: 2 } && last[0] == code) phone = last[1];
        if (phone is null && User.Identity?.IsAuthenticated != true) return RedirectToAction("Index", "Home");

        var url = $"api/orders/{Uri.EscapeDataString(code)}" + (phone is null ? "" : $"?phone={Uri.EscapeDataString(phone)}");
        var order = await _api.GetAsync<OrderDto>(url);
        if (order is null) return RedirectToAction("Index", "Home");
        return View(order);
    }
}
