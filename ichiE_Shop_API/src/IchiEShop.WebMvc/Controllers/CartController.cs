using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Helpers;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class CartController : Controller
{
    private readonly CartService _cart;
    private readonly ApiClient _api;

    public CartController(CartService cart, ApiClient api)
    {
        _cart = cart;
        _api = api;
    }

    private async Task<List<CartLine>> GetLinesAsync()
    {
        var lines = new List<CartLine>();
        foreach (var it in _cart.GetItems())
        {
            var p = await _api.GetAsync<ProductDetailDto>($"api/products/{it.ProductId}");
            if (p is null) continue;
            lines.Add(new CartLine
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
        return lines;
    }

    // Áp lại mã coupon đã lưu trong session (nếu có) theo tạm tính HIỆN TẠI — để giảm giá luôn khớp khi giỏ đổi
    private async Task<CartVm> BuildCartVmAsync()
    {
        var vm = new CartVm { Lines = await GetLinesAsync(), CouponCode = _cart.GetCouponCode() };
        if (!string.IsNullOrEmpty(vm.CouponCode) && vm.Subtotal > 0)
        {
            var (ok, data, _) = await _api.PostAsync<CouponValidationResult>("api/coupons/validate",
                new { code = vm.CouponCode, subtotal = vm.Subtotal });
            if (ok && data is { Valid: true }) vm.DiscountAmount = data.DiscountAmount;
            else _cart.SetCouponCode(null); // mã hết hạn/không còn hợp lệ theo tạm tính mới → tự gỡ
        }
        return vm;
    }

    private object BuildSummaryPayload(List<CartLine> lines)
    {
        var subtotal = lines.Sum(l => l.LineTotal);
        var count = lines.Sum(l => l.Quantity);
        return new
        {
            items = lines.Select(l => new
            {
                productId = l.ProductId,
                name = l.Name,
                image = ImageUrl.Resolve(l.Image),   // ảnh tải lên (B4) là URL tuyệt đối của API — không được cắt/ghép "/" (R17)
                variant = "Standard",
                price = l.Price,
                quantity = l.Quantity,
                lineTotal = l.LineTotal,
                href = $"/Products/Detail?id={l.ProductId}"
            }),
            subtotal,
            count,
            freeship = ShippingMethods.FreeShipThreshold   // ngưỡng miễn ship THẬT của server, ngăn giỏ dùng thay hằng JS (R16)
        };
    }

    private bool IsAjax() =>
        string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

    public async Task<IActionResult> Index()
    {
        var vm = await BuildCartVmAsync();

        // Gợi ý "Có thể bạn quan tâm" — sản phẩm bán chạy thật, loại các SP đã có trong giỏ
        var cartIds = vm.Lines.Select(l => l.ProductId).ToHashSet();
        var paged = await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=100");
        ViewBag.Suggestions = (paged?.Items ?? new List<ProductDto>())
            .Where(p => !cartIds.Contains(p.Id))
            .OrderByDescending(p => p.SoldCount)
            .Take(4)
            .ToList();

        return View(vm);
    }

    // Dữ liệu giỏ hàng cho cart-drawer (gọi từ main.js khi nạp trang / sau mỗi thay đổi)
    [HttpGet]
    public async Task<IActionResult> Summary()
    {
        return Json(BuildSummaryPayload(await GetLinesAsync()));
    }

    // Token CSRF mới cho AJAX giỏ hàng — dùng khi token in sẵn trên trang đã cũ (trang mở trước lúc đăng nhập/đăng xuất ở tab khác).
    [HttpGet]
    public IActionResult Token([FromServices] Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery)
    {
        Response.Headers.CacheControl = "no-store";
        return Json(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        _cart.Add(productId, quantity);
        if (IsAjax()) return Json(BuildSummaryPayload(await GetLinesAsync()));
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        _cart.Update(productId, quantity);
        if (_cart.GetItems().Count == 0) _cart.SetCouponCode(null); // giỏ rỗng thì bỏ luôn mã đang áp
        if (IsAjax()) return Json(BuildSummaryPayload(await GetLinesAsync()));
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        _cart.Remove(productId);
        if (_cart.GetItems().Count == 0) _cart.SetCouponCode(null); // giỏ rỗng thì bỏ luôn mã đang áp
        if (IsAjax()) return Json(BuildSummaryPayload(await GetLinesAsync()));
        return RedirectToAction("Index");
    }

    // Áp mã giảm giá THẬT qua api/coupons/validate (thay demo "ICHIE2024 luôn đúng" của bản tĩnh)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCoupon(string? code)
    {
        var lines = await GetLinesAsync();
        var subtotal = lines.Sum(l => l.LineTotal);

        if (string.IsNullOrWhiteSpace(code))
        {
            _cart.SetCouponCode(null);
            return Json(new { valid = true, message = "Đã bỏ mã giảm giá.", discountAmount = 0m, subtotal, total = subtotal });
        }

        var (ok, data, error) = await _api.PostAsync<CouponValidationResult>("api/coupons/validate",
            new { code = code.Trim(), subtotal });

        if (!ok || data is null)
        {
            return Json(new { valid = false, message = error ?? "Không kiểm tra được mã giảm giá.", discountAmount = 0m, subtotal, total = subtotal });
        }
        if (!data.Valid)
        {
            return Json(new { valid = false, message = data.Message, discountAmount = 0m, subtotal, total = subtotal });
        }

        _cart.SetCouponCode(code);
        var total = Math.Max(subtotal - data.DiscountAmount, 0);
        return Json(new { valid = true, message = data.Message, discountAmount = data.DiscountAmount, subtotal, total });
    }
}
