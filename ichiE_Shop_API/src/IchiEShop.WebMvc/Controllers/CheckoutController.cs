using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class CheckoutController : Controller
{
    // Bám ĐÚNG công thức server thật (OrderService.CreateAsync) để hiển thị xem trước khớp số tiền sẽ bị tính khi đặt hàng
    private const decimal FreeshipThreshold = 500_000m;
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

    public async Task<IActionResult> Index()
    {
        var cart = await BuildCartAsync();
        if (cart.Lines.Count == 0) return RedirectToAction("Index", "Cart");

        var couponCode = _cart.GetCouponCode();
        decimal discount = 0;
        if (!string.IsNullOrEmpty(couponCode) && cart.Subtotal > 0)
        {
            var (ok, data, _) = await _api.PostAsync<CouponValidationResult>("api/coupons/validate",
                new { code = couponCode, subtotal = cart.Subtotal });
            if (ok && data is { Valid: true }) discount = data.DiscountAmount;
            else couponCode = null; // mã không còn hợp lệ theo tạm tính hiện tại
        }

        var shippingFee = cart.Subtotal >= FreeshipThreshold ? 0 : 30_000m;
        var total = Math.Max(cart.Subtotal + shippingFee - discount, 0);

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
        {
            ViewBag.Cart = await BuildCartAsync();
            return View("Index", vm);
        }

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
            ViewBag.Cart = await BuildCartAsync();
            return View("Index", vm);
        }
        _cart.Clear();
        // Nhớ đơn vừa đặt (mã + SĐT người nhận) trong session để khách vãng lai xem lại trang thành công.
        HttpContext.Session.SetString(LastOrderSessionKey, $"{data.OrderCode}|{vm.RecipientPhone}");
        return RedirectToAction("Success", new { code = data.OrderCode });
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
