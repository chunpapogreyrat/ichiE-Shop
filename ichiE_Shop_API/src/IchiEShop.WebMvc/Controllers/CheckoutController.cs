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
            userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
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
        return RedirectToAction("Success", new { code = data.OrderCode });
    }

    public async Task<IActionResult> Success(string code)
    {
        var order = await _api.GetAsync<OrderDto>($"api/orders/{code}");
        if (order is null) return RedirectToAction("Index", "Home");
        return View(order);
    }
}
