using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class CheckoutController : Controller
{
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
                Quantity = it.Quantity
            });
        }
        return vm;
    }

    public async Task<IActionResult> Index()
    {
        var cart = await BuildCartAsync();
        if (cart.Lines.Count == 0) return RedirectToAction("Index", "Cart");
        ViewBag.Cart = cart;
        return View(new CheckoutVm { CouponCode = _cart.GetCouponCode() });
    }

    [HttpPost]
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
            note = vm.Note,
            paymentMethod = vm.PaymentMethod,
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

    public IActionResult Success(string code)
    {
        ViewBag.Code = code;
        return View();
    }
}
