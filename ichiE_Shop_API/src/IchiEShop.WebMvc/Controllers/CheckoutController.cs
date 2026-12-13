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
    private readonly CartLineBuilder _lines;

    /// <summary>Ví ZaloPay chỉ mở khi đã có mã ứng dụng (ZaloPay:AppId, cùng biến ZALOPAY_APP_ID với Core).</summary>
    private readonly bool _zaloPayEnabled;

    public CheckoutController(CartService cart, ApiClient api, CartLineBuilder lines, IConfiguration config)
    {
        _cart = cart;
        _api = api;
        _lines = lines;
        _zaloPayEnabled = !string.IsNullOrWhiteSpace(config["ZaloPay:AppId"]);
    }

    // Đọc lại tạm tính/phí ship/giảm giá/tổng — dùng chung cho GET Index và cho lần re-render khi POST Place thất bại
    // validation, để trang không hiện "0đ" sai lệch (khoảng trống trước Sprint B3: ViewBag totals không được set lại
    // khi ModelState invalid).
    // CouponNotice: mã trên trang vừa bị gỡ hoặc chưa kiểm tra được — phải nói cho khách vì tổng tiền đã khác.
    private async Task<(decimal ShippingFee, decimal Discount, decimal Total, string? CouponCode, string? CouponNotice)> BuildTotalsAsync(
        CartVm cart, string? couponCode, string? shippingMethod)
    {
        decimal discount = 0;
        string? notice = null;
        if (!string.IsNullOrEmpty(couponCode) && cart.Subtotal > 0)
        {
            var (ok, data, _) = await _api.PostAsync<CouponValidationResult>("api/coupons/validate",
                new { code = couponCode, subtotal = cart.Subtotal });
            if (ok && data is { Valid: true }) discount = data.DiscountAmount;
            else
            {
                if (ok && data is not null)
                {
                    notice = $"Đã bỏ mã {couponCode}: {data.Message}";
                    if (cart.Unloaded == 0) _cart.SetCouponCode(null);   // mã không còn hợp lệ theo tạm tính hiện tại
                }
                else notice = $"Chưa kiểm tra được mã {couponCode} nên tạm bỏ khỏi đơn. Bạn bấm Áp dụng để thử lại nhé.";
                couponCode = null;
            }
        }

        // Phí vận chuyển theo phương thức đã chọn — cùng công thức API dùng khi đặt hàng thật (Sprint B3, vá R5).
        var shippingFee = ShippingMethods.CalculateFee(shippingMethod, cart.Subtotal);
        var total = Math.Max(cart.Subtotal + shippingFee - discount, 0);
        return (shippingFee, discount, total, couponCode, notice);
    }

    public async Task<IActionResult> Index()
    {
        var cart = await _lines.BuildAsync();
        // Giỏ chưa tải đủ thì chưa cho thanh toán: khách sẽ thấy thiếu món và sai tổng tiền. Trang giỏ nói rõ lý do.
        if (cart.Lines.Count == 0 || cart.Unloaded > 0) return RedirectToAction("Index", "Cart");
        if (cart.HasOverStock)
        {
            TempData["CartNotice"] = "Có sản phẩm vượt số lượng còn bán. Bạn giảm số lượng hoặc xóa bớt rồi thanh toán nhé.";
            return RedirectToAction("Index", "Cart");
        }

        var (shippingFee, discount, total, couponCode, couponNotice) = await BuildTotalsAsync(cart, _cart.GetCouponCode(), null);

        ViewBag.Cart = cart;
        ViewBag.ShippingFee = shippingFee;
        ViewBag.Discount = discount;
        ViewBag.Total = total;
        ViewBag.CouponNotice = couponNotice;

        // Khách đã đăng nhập: điền sẵn địa chỉ mặc định trong sổ địa chỉ và cho chọn nhanh địa chỉ khác.
        var addresses = new List<AddressDto>();
        var vm = new CheckoutVm { CouponCode = couponCode, RequestId = NewRequestId() };
        if (User.Identity?.IsAuthenticated == true)
        {
            addresses = await _api.GetAsync<List<AddressDto>>("api/addresses") ?? new();
            var def = addresses.FirstOrDefault(a => a.IsDefault) ?? addresses.FirstOrDefault();
            if (def is not null)
            {
                vm.RecipientName = def.RecipientName;
                vm.RecipientPhone = def.Phone ?? "";
                vm.Province = def.Province;
                vm.Ward = def.Ward;
                vm.ShippingAddress = def.AddressLine;
            }
        }
        ViewBag.Addresses = addresses;
        ViewBag.ZaloPayEnabled = _zaloPayEnabled;

        return View(vm);
    }

    private static string NewRequestId() => Guid.NewGuid().ToString("N");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Place(CheckoutVm vm)
    {
        var items = _cart.GetItems();
        if (items.Count == 0) return RedirectToAction("Index", "Cart");
        // Trang mở từ trước khi ẩn ví (hoặc form tự sửa): báo ngay, đừng tạo đơn không trả tiền được.
        if (!_zaloPayEnabled && string.Equals(vm.PaymentMethod?.Trim(), ZaloPay, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(vm.PaymentMethod), "Ví ZaloPay đang tạm ngưng. Bạn chọn phương thức thanh toán khác nhé.");
        if (!ModelState.IsValid)
            return await ReRenderIndexAsync(vm);

        var body = new
        {
            recipientName = vm.RecipientName,
            recipientPhone = vm.RecipientPhone,
            recipientEmail = vm.RecipientEmail,
            shippingAddress = vm.ShippingAddress,
            province = vm.Province,
            ward = vm.Ward,
            note = vm.Note,
            paymentMethod = vm.PaymentMethod,
            shippingMethod = vm.ShippingMethod,
            couponCode = vm.CouponCode,
            requestId = string.IsNullOrWhiteSpace(vm.RequestId) ? null : vm.RequestId,
            items = items.Select(i => new { productId = i.ProductId, quantity = i.Quantity, variantId = i.VariantId, consignmentItemId = i.ConsignmentItemId })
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

        // Chọn VNPay: chuyển thẳng sang trang thanh toán. Không tạo được đường dẫn (cổng chưa cấu hình, lỗi mạng) thì đơn
        // vẫn giữ, khách thấy lý do + nút "Thanh toán lại" ở trang thành công.
        if (string.Equals(data.PaymentMethod, VnPay, StringComparison.OrdinalIgnoreCase))
        {
            var (url, payError) = await StartVnPayAsync(data.OrderCode, vm.RecipientPhone);
            if (url is not null) return Redirect(url);
            TempData[PaymentFlashError] = payError;
        }
        else if (string.Equals(data.PaymentMethod, ZaloPay, StringComparison.OrdinalIgnoreCase))
        {
            var (url, payError) = await StartZaloPayAsync(data.OrderCode, vm.RecipientPhone);
            if (url is not null) return Redirect(url);
            TempData[PaymentFlashError] = payError;
        }
        return RedirectToAction("Success", new { code = data.OrderCode });
    }

    private const string VnPay = "VNPAY";
    private const string ZaloPay = "ZALOPAY";
    private const string PaymentFlashOk = "PaymentOk";
    private const string PaymentFlashError = "PaymentError";

    /// <summary>SĐT người nhận của đơn vừa đặt trong phiên này (khách vãng lai dùng để chứng minh là chủ đơn).</summary>
    private string? SessionPhoneFor(string code)
    {
        var last = HttpContext.Session.GetString(LastOrderSessionKey)?.Split('|', 2);
        return last is { Length: 2 } && last[0] == code ? last[1] : null;
    }

    /// <summary>Xin Core đường dẫn thanh toán VNPay (Core giữ chuỗi bí mật và ký). Trả (url, null) hoặc (null, lý do).</summary>
    private async Task<(string? Url, string? Error)> StartVnPayAsync(string code, string? phone)
    {
        var (ok, pay, error) = await _api.PostAsync<VnPayPaymentUrlDto>($"api/payments/vnpay/{Uri.EscapeDataString(code)}",
            new { phone, clientIp = HttpContext.Connection.RemoteIpAddress?.ToString() });
        if (ok && pay is not null && Uri.TryCreate(pay.PaymentUrl, UriKind.Absolute, out var u)
            && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp))
            return (pay.PaymentUrl, null);
        return (null, error ?? "Chưa chuyển được sang cổng VNPay. Vui lòng thử lại sau.");
    }

    /// <summary>Thanh toán lại một đơn VNPay chưa trả tiền (từ trang thành công hoặc chi tiết đơn).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayVnPay(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return RedirectToAction("Index", "Home");
        var phone = SessionPhoneFor(code);
        if (phone is null && User.Identity?.IsAuthenticated != true) return RedirectToAction("Index", "Home");

        var (url, error) = await StartVnPayAsync(code, phone);
        if (url is not null) return Redirect(url);
        TempData[PaymentFlashError] = error;
        return RedirectToAction("Success", new { code });
    }

    /// <summary>
    /// VNPay đưa khách quay về đây kèm kết quả đã ký. Core kiểm chữ ký, số tiền rồi cập nhật đơn; trang này chỉ hiện kết quả.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> VnPayReturn()
    {
        if (!Request.Query.ContainsKey("vnp_TxnRef")) return RedirectToAction("Index", "Home");
        var result = await _api.GetAsync<VnPayResultDto>("api/payments/vnpay/return" + Request.QueryString.Value);
        if (result?.OrderCode is null)
            return View("VnPayError");   // chữ ký sai / không thấy giao dịch — không tin, không cập nhật gì

        if (result.Success || result.PaymentStatus == "Paid")
            TempData[PaymentFlashOk] = "Thanh toán VNPay thành công" + (result.TransactionNo is null ? "." : $" (mã giao dịch {result.TransactionNo}).");
        else
            TempData[PaymentFlashError] = "Thanh toán chưa thành công: " + (result.Reason ?? "không rõ lý do") + ". Bạn có thể thanh toán lại.";
        return RedirectToAction("Success", new { code = result.OrderCode });
    }

    /// <summary>
    /// IPN của VNPay đi qua Web MVC (địa chỉ công khai duy nhất khi mở bằng Cloudflare Tunnel) rồi chuyển nguyên sang Core.
    /// Khai báo trong trang quản lý sandbox: https://&lt;tên-miền&gt;/Checkout/VnPayIpn
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> VnPayIpn()
    {
        // Cùng hàm xử lý với trang quay về ở Core (endpoint "return" trả kèm phong bì nên ApiClient đọc được); ở đây chỉ
        // rút lại đúng 2 khóa VNPay chờ.
        var r = await _api.GetAsync<VnPayResultDto>("api/payments/vnpay/return" + Request.QueryString.Value);
        return Json(new VnPayIpnResponse { RspCode = r?.RspCode ?? "99", Message = r?.Message ?? "Unknown error" });
    }

    // ───────────── ZaloPay (thay MoMo) ─────────────

    /// <summary>Xin Core đường dẫn thanh toán ZaloPay (Core giữ khóa, ký và gọi API tạo đơn). Trả (url, null) hoặc (null, lý do).</summary>
    private async Task<(string? Url, string? Error)> StartZaloPayAsync(string code, string? phone)
    {
        var (ok, pay, error) = await _api.PostAsync<ZaloPayPaymentUrlDto>($"api/payments/zalopay/{Uri.EscapeDataString(code)}", new { phone });
        if (ok && pay is not null && Uri.TryCreate(pay.PaymentUrl, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps)
            return (pay.PaymentUrl, null);
        return (null, error ?? "Chưa chuyển được sang ZaloPay. Vui lòng thử lại sau.");
    }

    /// <summary>Thanh toán lại một đơn ZaloPay chưa trả tiền (từ trang thành công hoặc chi tiết đơn).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayZaloPay(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return RedirectToAction("Index", "Home");
        var phone = SessionPhoneFor(code);
        if (phone is null && User.Identity?.IsAuthenticated != true) return RedirectToAction("Index", "Home");

        var (url, error) = await StartZaloPayAsync(code, phone);
        if (url is not null) return Redirect(url);
        TempData[PaymentFlashError] = error;
        return RedirectToAction("Success", new { code });
    }

    /// <summary>
    /// ZaloPay đưa khách về đây kèm checksum. Core kiểm checksum rồi hỏi lại ZaloPay kết quả thật và cập nhật đơn; trang này
    /// chỉ hiện kết quả.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ZaloPayReturn()
    {
        if (!Request.Query.ContainsKey("apptransid")) return RedirectToAction("Index", "Home");
        var result = await _api.GetAsync<ZaloPayResultDto>("api/payments/zalopay/return" + Request.QueryString.Value);
        if (result is not { Valid: true } || result.OrderCode is null)
            return View("VnPayError");   // checksum sai / không thấy giao dịch — không tin, không cập nhật gì

        if (result.Success || result.PaymentStatus == "Paid")
            TempData[PaymentFlashOk] = "Thanh toán ZaloPay thành công" + (result.TransactionNo is null ? "." : $" (mã giao dịch {result.TransactionNo}).");
        else if (result.Processing)
            TempData[PaymentFlashError] = (result.Reason ?? "ZaloPay đang xử lý giao dịch") + " Nếu ví đã bị trừ tiền, đơn sẽ tự cập nhật khi ZaloPay xác nhận.";
        else
            TempData[PaymentFlashError] = "Thanh toán chưa thành công: " + (result.Reason ?? "không rõ lý do") + ". Bạn có thể thanh toán lại.";
        return RedirectToAction("Success", new { code = result.OrderCode });
    }

    /// <summary>
    /// Callback của ZaloPay đi qua Web MVC (địa chỉ công khai khi mở bằng Cloudflare Tunnel) rồi chuyển sang Core. Khai báo
    /// <c>ZALOPAY_CALLBACK_URL=https://&lt;tên-miền&gt;/Checkout/ZaloPayCallback</c>. Localhost không nhận được — trang quay về
    /// đã tự hỏi lại ZaloPay nên vẫn xác nhận được đơn.
    /// </summary>
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> ZaloPayCallback([FromBody] ZaloPayCallbackDto? dto)
    {
        var (ok, r, _) = await _api.PostAsync<ZaloPayCallbackResponse>("api/payments/zalopay/callback/relay", dto ?? new ZaloPayCallbackDto());
        return Json(ok && r is not null ? r : new ZaloPayCallbackResponse { ReturnCode = 0, ReturnMessage = "relay error" });
    }

    // Dựng lại đúng model + ViewBag của Index (giỏ hàng, phí ship theo phương thức đã chọn, sổ địa chỉ) khi Place
    // thất bại (validation hoặc API từ chối) — tránh trang hiện "0đ" sai lệch hoặc thiếu ô chọn địa chỉ đã lưu.
    private async Task<IActionResult> ReRenderIndexAsync(CheckoutVm vm)
    {
        var cartVm = await _lines.BuildAsync();
        var (shippingFee, discount, total, couponCode, couponNotice) = await BuildTotalsAsync(cartVm, vm.CouponCode, vm.ShippingMethod);
        // View đọc mã giảm giá từ Model: mã vừa hết hiệu lực phải được gỡ khỏi form, nếu không lần bấm sau lại bị từ chối.
        vm.CouponCode = couponCode;
        vm.RequestId ??= NewRequestId();
        ViewBag.CouponNotice = couponNotice;
        if (cartVm.UnloadedNotice is { } unloaded) ModelState.AddModelError(string.Empty, unloaded);
        ViewBag.Cart = cartVm;
        ViewBag.ShippingFee = shippingFee;
        ViewBag.Discount = discount;
        ViewBag.Total = total;
        ViewBag.Addresses = User.Identity?.IsAuthenticated == true
            ? await _api.GetAsync<List<AddressDto>>("api/addresses") ?? new()
            : new List<AddressDto>();
        ViewBag.ZaloPayEnabled = _zaloPayEnabled;
        return View("Index", vm);
    }

    public async Task<IActionResult> Success(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return RedirectToAction("Index", "Home");

        // API chỉ trả đơn cho chủ đơn (token) hoặc người biết SĐT người nhận — không đủ điều kiện thì API trả 404.
        // Khách vãng lai chỉ xem được đơn mình vừa đặt trong phiên này, không thể dò mã đơn của người khác.
        var phone = SessionPhoneFor(code);
        if (phone is null && User.Identity?.IsAuthenticated != true) return RedirectToAction("Index", "Home");

        var url = $"api/orders/{Uri.EscapeDataString(code)}" + (phone is null ? "" : $"?phone={Uri.EscapeDataString(phone)}");
        var order = await _api.GetAsync<OrderDto>(url);
        if (order is null) return RedirectToAction("Index", "Home");
        if (IsBankTransfer(order))
            ViewData["BankTransfer"] = await BankTransferInfoAsync(order.OrderCode, phone, check: false);
        return View(order);
    }

    // ───────────── Chuyển khoản ngân hàng tự xác nhận (SePay) ─────────────

    private static bool IsBankTransfer(OrderDto o) =>
        string.Equals(o.PaymentMethod, "BANK", StringComparison.OrdinalIgnoreCase) && o.PaymentStatus != "Paid" && o.OrderStatus != "Cancelled";

    private async Task<BankTransferInfoDto?> BankTransferInfoAsync(string code, string? phone, bool check)
    {
        var path = $"api/payments/bank-transfer/{Uri.EscapeDataString(code)}" + (check ? "/check" : "");
        var (ok, info, _) = await _api.PostAsync<BankTransferInfoDto>(path, new { phone });
        return ok ? info : null;
    }

    /// <summary>Trang thành công / chi tiết đơn hỏi vài giây một lần: Core hỏi SePay xem tiền của đơn đã về chưa.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BankTransferStatus(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return BadRequest();
        var phone = SessionPhoneFor(code);
        if (phone is null && User.Identity?.IsAuthenticated != true) return Unauthorized();
        var info = await BankTransferInfoAsync(code, phone, check: true);
        return info is null ? NotFound() : Json(new { paid = info.Paid, notice = info.Notice });
    }
}
