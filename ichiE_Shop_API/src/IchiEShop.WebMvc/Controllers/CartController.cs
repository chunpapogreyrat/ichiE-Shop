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
    private readonly CartLineBuilder _lines;

    public CartController(CartService cart, ApiClient api, CartLineBuilder lines)
    {
        _cart = cart;
        _api = api;
        _lines = lines;
    }

    // Dòng giỏ dựng chung với Thanh toán (CartLineBuilder) — giá/biến thể/món 2nd lấy lại từ API mỗi lần.
    private Task<List<CartLine>> GetLinesAsync() => _lines.BuildAsync();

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
                key = l.Key,
                name = l.Name,
                image = ImageUrl.Resolve(l.Image),   // ảnh tải lên (B4) là URL tuyệt đối của API — không được cắt/ghép "/" (R17)
                variant = l.VariantName ?? "",
                price = l.Price,
                quantity = l.Quantity,
                isUsed = l.IsUsed,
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
    public async Task<IActionResult> Add(int productId, int quantity = 1, int? variantId = null, int? consignmentItemId = null)
    {
        // Sản phẩm có biến thể mà chưa chọn (bấm "Thêm giỏ" từ thẻ ở trang chủ/danh sách) → đưa khách sang trang chi tiết để chọn.
        if (variantId is null && consignmentItemId is null)
        {
            var p = await _api.GetAsync<ProductDetailDto>($"api/products/{productId}");
            if (p is not null && p.Variants.Count > 0)
            {
                var url = $"/Products/Detail?id={productId}";
                if (IsAjax()) return Json(new { needVariant = true, url, message = "Sản phẩm có nhiều phiên bản — chọn phiên bản bạn muốn nhé." });
                return Redirect(url);
            }
        }

        _cart.Add(productId, quantity, variantId, consignmentItemId);
        if (IsAjax()) return Json(BuildSummaryPayload(await GetLinesAsync()));
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(string? key, int quantity, int? productId = null)
    {
        _cart.Update(key ?? CartItem.MakeKey(productId ?? 0, null, null), quantity);
        if (_cart.GetItems().Count == 0) _cart.SetCouponCode(null); // giỏ rỗng thì bỏ luôn mã đang áp
        if (IsAjax()) return Json(BuildSummaryPayload(await GetLinesAsync()));
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(string? key, int? productId = null)
    {
        _cart.Remove(key ?? CartItem.MakeKey(productId ?? 0, null, null));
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
