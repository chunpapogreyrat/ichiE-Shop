using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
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
    private Task<CartVm> GetCartAsync() => _lines.BuildAsync();

    // Áp lại mã coupon đã lưu trong session (nếu có) theo tạm tính HIỆN TẠI — để giảm giá luôn khớp khi giỏ đổi
    private async Task<CartVm> BuildCartVmAsync()
    {
        var vm = await GetCartAsync();
        vm.CouponCode = _cart.GetCouponCode();
        if (!string.IsNullOrEmpty(vm.CouponCode) && vm.Subtotal > 0)
        {
            var (ok, data, _) = await _api.PostAsync<CouponValidationResult>("api/coupons/validate",
                new { code = vm.CouponCode, subtotal = vm.Subtotal });
            if (ok && data is { Valid: true }) vm.DiscountAmount = data.DiscountAmount;
            else if (ok && data is not null && vm.Unloaded == 0)
            {
                // Mã hết hạn/không còn hợp lệ theo tạm tính mới → tự gỡ. Chưa hỏi được, hoặc giỏ mới tải được một phần, thì giữ mã.
                _cart.SetCouponCode(null);
                ViewData["CouponNotice"] = $"Đã bỏ mã {vm.CouponCode}: {data.Message}";
                vm.CouponCode = null;
            }
            else ViewData["CouponNotice"] = $"Chưa kiểm tra được mã {vm.CouponCode}. Bạn tải lại trang sau ít phút nhé.";
        }
        return vm;
    }

    private object BuildSummaryPayload(CartVm cart, string? notice = null)
    {
        var lines = cart.Lines;
        var subtotal = cart.Subtotal;
        var count = lines.Sum(l => l.Quantity) + cart.Unloaded;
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
                max = l.MaxQuantity,
                overStock = l.OverStock,
                isUsed = l.IsUsed,
                lineTotal = l.LineTotal,
                href = $"/Products/Detail?id={l.ProductId}"
            }),
            subtotal,
            count,
            notice,   // câu báo khi số lượng bị hạ theo tồn kho
            unloadedNotice = cart.UnloadedNotice,   // có món chưa tải được: ngăn giỏ nói rõ thay vì hiện "đang trống"
            freeship = ShippingMethods.FreeShipThreshold   // ngưỡng miễn ship THẬT của server, ngăn giỏ dùng thay hằng JS (R16)
        };
    }

    // Tồn của đúng thứ khách chọn: biến thể (còn bật bán) hoặc sản phẩm. null = biến thể không còn bán.
    private static int? StockOf(ProductDetailDto p, int? variantId) =>
        variantId is int id ? p.Variants.FirstOrDefault(v => v.Id == id)?.StockQuantity : p.StockQuantity;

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
        return Json(BuildSummaryPayload(await GetCartAsync()));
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
        // Hàng mới: không cho giỏ vượt tồn kho (tính cả số đã có trong giỏ, theo từng biến thể).
        if (consignmentItemId is null && await _api.GetAsync<ProductDetailDto>($"api/products/{productId}") is { } p)
        {
            if (variantId is null && p.Variants.Count > 0)
            {
                var url = $"/Products/Detail?id={productId}";
                if (IsAjax()) return Json(new { needVariant = true, url, message = "Sản phẩm có nhiều phiên bản — chọn phiên bản bạn muốn nhé." });
                return Redirect(url);
            }

            var error = StockOf(p, variantId) is { } stock
                ? CartStock.AddError(stock, _cart.QuantityOf(CartItem.MakeKey(productId, variantId, null)), quantity)
                : "Phiên bản này không còn bán.";
            if (error is not null)
            {
                if (IsAjax()) return Json(new { blocked = true, message = error });
                TempData["CartNotice"] = error;
                return RedirectToAction("Index");
            }
        }

        _cart.Add(productId, quantity, variantId, consignmentItemId);
        if (IsAjax()) return Json(BuildSummaryPayload(await GetCartAsync()));
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(string? key, int quantity, int? productId = null)
    {
        key ??= CartItem.MakeKey(productId ?? 0, null, null);
        string? notice = null;
        var item = _cart.GetItems().FirstOrDefault(i => i.Key == key);
        if (quantity > 0 && item is { ConsignmentItemId: null }
            && await _api.GetAsync<ProductDetailDto>($"api/products/{item.ProductId}") is { } p
            && StockOf(p, item.VariantId) is { } stock && quantity > CartStock.Max(stock))
        {
            // Hạ về số còn bán. Vừa hết hàng thì giữ dòng (số 1) kèm cảnh báo, khách tự quyết định xóa.
            notice = stock > 0 ? CartStock.LimitText(stock) + "." : "Sản phẩm này tạm hết hàng.";
            quantity = Math.Max(1, CartStock.Max(stock));
        }
        _cart.Update(key, quantity);
        if (_cart.GetItems().Count == 0) _cart.SetCouponCode(null); // giỏ rỗng thì bỏ luôn mã đang áp
        if (IsAjax()) return Json(BuildSummaryPayload(await GetCartAsync(), notice));
        if (notice is not null) TempData["CartNotice"] = notice;
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(string? key, int? productId = null)
    {
        _cart.Remove(key ?? CartItem.MakeKey(productId ?? 0, null, null));
        if (_cart.GetItems().Count == 0) _cart.SetCouponCode(null); // giỏ rỗng thì bỏ luôn mã đang áp
        if (IsAjax()) return Json(BuildSummaryPayload(await GetCartAsync()));
        return RedirectToAction("Index");
    }

    // Áp mã giảm giá THẬT qua api/coupons/validate (thay demo "ICHIE2024 luôn đúng" của bản tĩnh)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCoupon(string? code)
    {
        var cart = await GetCartAsync();
        var subtotal = cart.Subtotal;

        if (string.IsNullOrWhiteSpace(code))
        {
            _cart.SetCouponCode(null);
            return Json(new { valid = true, message = "Đã bỏ mã giảm giá.", discountAmount = 0m, subtotal, total = subtotal });
        }

        if (cart.Unloaded > 0)   // tạm tính đang thiếu món → kiểm điều kiện của mã sẽ sai
            return Json(new { valid = false, message = "Chưa tải đủ giỏ hàng để kiểm tra mã. Bạn thử lại sau ít phút nhé.", discountAmount = 0m, subtotal, total = subtotal });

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
