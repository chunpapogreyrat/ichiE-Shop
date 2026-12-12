using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Helpers;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class HomeController : Controller
{
    private static readonly Dictionary<string, string> ConditionLabels = new()
    {
        ["like-new"] = "Như mới (99%)",
        ["good"] = "Tốt · còn box",
        ["painted"] = "Đã sơn / custom",
        ["missing"] = "Thiếu phụ kiện"
    };

    private readonly ApiClient _api;
    public HomeController(ApiClient api) => _api = api;

    private bool IsAjax() =>
        string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

    private string? FirstModelError() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();

    public async Task<IActionResult> Index()
    {
        var paged = await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=100&sort=newest");
        var all = paged?.Items ?? new List<ProductDto>();
        var series = await _api.GetAsync<List<SeriesDto>>("api/series") ?? new List<SeriesDto>();
        var banners = await _api.GetAsync<List<BannerDto>>("api/banners") ?? new List<BannerDto>();

        var latest = all.Take(8).ToList();
        var vm = new HomeIndexVm
        {
            Banners = banners,
            NewArrivals = latest,
            StatusPicks = all.Where(p => (p.ProductStatus == "New" || p.ProductStatus == "PreOrder")
                                      && latest.All(l => l.Id != p.Id)).Take(12).ToList(),
            Deals = all.Where(p => p.ProductStatus == "Sale"
                                || (p.SalePrice.HasValue && p.SalePrice < p.Price)).Take(12).ToList(),
            Series = series.Where(s => s.IsActive && !string.IsNullOrEmpty(s.Icon)).ToList()
        };
        return View(vm);
    }

    public async Task<IActionResult> About()
    {
        var paged = await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=1");
        var categories = await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new List<CategoryDto>();
        ViewBag.ProductCount = paged?.TotalItems ?? 0;
        ViewBag.CategoryCount = categories.Count(c => c.IsActive);
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Contact()
    {
        ViewBag.BlogCategories = await _api.GetAsync<List<BlogCategoryDto>>("api/blog/categories") ?? new List<BlogCategoryDto>();
        ViewBag.ProductCategories = await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new List<CategoryDto>();
        return View(new ContactVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.PublicForms)]
    public async Task<IActionResult> Contact(ContactVm vm)
    {
        if (!ModelState.IsValid)
        {
            if (IsAjax()) return Json(new { success = false, message = FirstModelError() ?? "Vui lòng kiểm tra lại thông tin." });
            return View(vm);
        }
        var (ok, data, error) = await _api.PostAsync<ContactRequestDto>("api/contact",
            new { fullName = vm.FullName, email = vm.Email, phone = vm.Phone, subject = vm.Subject, message = vm.Message });
        if (!ok)
        {
            if (IsAjax()) return Json(new { success = false, message = error ?? "Gửi liên hệ thất bại." });
            ModelState.AddModelError(string.Empty, error ?? "Gửi liên hệ thất bại.");
            return View(vm);
        }
        if (IsAjax()) return Json(new { success = true, code = data?.Code ?? "OK" });
        TempData["ContactCode"] = data?.Code ?? "OK";
        return RedirectToAction(nameof(Contact));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.PublicForms)]
    public async Task<IActionResult> SubmitArticle(ArticleSubmitVm vm, List<IFormFile>? photos)
    {
        if (!ModelState.IsValid)
            return Json(new { success = false, message = FirstModelError() ?? "Vui lòng điền đủ thông tin bắt buộc." });

        // Gửi kèm ảnh (R15): chuyển tiếp multipart cho API, MVC không tự lưu file.
        var (ok, _, error) = await _api.PostFilesAsync<BlogPostDto>("api/blog/submit-form", photos ?? new(), new Dictionary<string, string?>
        {
            ["blogCategoryId"] = vm.CategoryId.ToString(),
            ["title"] = vm.Title,
            ["content"] = vm.Content,
            ["submitterName"] = vm.AuthorName,
            ["submitterContact"] = vm.Contact
        });
        if (!ok) return Json(new { success = false, message = error ?? "Gửi bài viết thất bại." });
        return Json(new { success = true, title = vm.Title });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(IchiEShop.WebMvc.Services.RateLimits.PublicForms)]
    public async Task<IActionResult> SubmitConsignment(ConsignmentSubmitVm vm, List<IFormFile>? photos)
    {
        if (!ModelState.IsValid)
            return Json(new { success = false, message = FirstModelError() ?? "Vui lòng điền đủ thông tin bắt buộc." });

        decimal? price = null;
        if (!string.IsNullOrWhiteSpace(vm.Price))
        {
            var digits = new string(vm.Price.Where(char.IsDigit).ToArray());
            if (digits.Length > 0 && decimal.TryParse(digits, out var p)) price = p;
        }

        var (ok, _, error) = await _api.PostFilesAsync<ConsignmentItemDto>("api/consignment/submit-form", photos ?? new(), new Dictionary<string, string?>
        {
            ["name"] = vm.ItemName,
            ["categoryCode"] = vm.CategoryCode,
            ["condition"] = vm.Condition,
            ["conditionLabel"] = ConditionLabels.GetValueOrDefault(vm.Condition, vm.Condition),
            ["originalPrice"] = price?.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["sellerName"] = vm.ContactName,
            ["sellerContact"] = vm.Contact,
            ["description"] = vm.Desc
        });
        if (!ok) return Json(new { success = false, message = error ?? "Gửi thông tin ký gửi thất bại." });
        return Json(new { success = true, name = vm.ItemName });
    }

    // Trang lỗi 500 (UseExceptionHandler). Trước đây trả View() không model → chính trang lỗi ném NullReferenceException.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    // Trang theo mã trạng thái (UseStatusCodePagesWithReExecute("/Home/StatusCodePage/{0}")): chỉ vẽ trang 404 của
    // thiết kế cho request trang thường. Mã khác, request AJAX/fetch (cần nguyên phản hồi để JS xử lý) và file tĩnh thiếu
    // (ảnh lỗi đã có onerror thay placeholder) thì trả rỗng — giữ nguyên hành vi cũ, vẫn đúng mã trạng thái gốc.
    public IActionResult StatusCodePage(int id)
    {
        var originalPath = HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodeReExecuteFeature>()?.OriginalPath ?? "";
        if (id != StatusCodes.Status404NotFound || IsAjax() || System.IO.Path.HasExtension(originalPath))
            return new EmptyResult();
        return View("NotFound");
    }

    // Chatbot "Theo dõi đơn hàng" (mọi trang): tra đơn bằng mã + SĐT người nhận — API chỉ trả đơn khi SĐT khớp
    // (hoặc là chủ đơn/Admin). POST + CSRF để mã đơn và SĐT không nằm trên URL/log. Trả đúng phần cần xem,
    // không trả địa chỉ/tên người nhận. Trước đây widget hiện cứng "Đơn demo…" với mọi mã (audit 2026-10-16).
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(RateLimits.PublicForms)]
    public async Task<IActionResult> TrackOrder(string? code, string? phone)
    {
        code = code?.Trim().TrimStart('#').ToUpperInvariant();
        phone = phone?.Trim();
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(phone))
            return Json(new { success = false, message = "Nhập mã đơn và số điện thoại nhận hàng." });

        var order = await _api.GetAsync<OrderDto>($"api/orders/{Uri.EscapeDataString(code)}?phone={Uri.EscapeDataString(phone)}");
        if (order is null)
            return Json(new { success = false, message = "Không tìm thấy đơn khớp mã và số điện thoại này." });

        return Json(new
        {
            success = true,
            code = order.OrderCode,
            status = OrderStatusText.Label(order.OrderStatus),
            payment = order.PaymentStatus == PaymentStatuses.Unpaid ? null
                : PaymentStatuses.CustomerLabel(order.OrderStatus, order.PaymentStatus).ToLowerInvariant(),
            total = order.GrandTotal.ToString("N0", Money.Vi) + "đ",
            items = order.Items.Sum(i => i.Quantity),
            createdAt = VnTime.Format(order.CreatedAt, "dd/MM/yyyy HH:mm")
        });
    }

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    // Khung chat mở lần đầu: shop có bật trợ lý AI không, khách còn mấy câu hôm nay.
    [HttpGet]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> AssistantStatus()
    {
        var (ok, status, _) = await _api.PostAsync<AssistantStatusDto>("api/assistant/status", new AssistantVisitorDto { ClientIp = ClientIp });
        return Json(new
        {
            enabled = ok && status!.Enabled, limit = status?.Limit ?? 0, remaining = status?.Remaining ?? 0,
            provider = status?.Provider, adultsOnly = status?.AdultsOnly ?? false
        });
    }

    // Khách hỏi trợ lý AI. Hạn mức theo ngày, gọi AI và chọn sản phẩm đều ở Core; ở đây chỉ đổi giá, ảnh, đường dẫn ra
    // dạng hiển thị. history = các câu vừa hỏi trong khung chat (JSON) để hiểu câu nối tiếp như "còn cái nào rẻ hơn không".
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(RateLimits.Assistant)]
    public async Task<IActionResult> AskAssistant(string? question, string? history, bool adult = false)
    {
        var (ok, answer, error) = await _api.PostAsync<AssistantAnswerDto>("api/assistant/ask", new AskAssistantDto
        {
            Question = question?.Trim() ?? "", History = ParseHistory(history), ClientIp = ClientIp, AdultConfirmed = adult
        });
        if (!ok || answer is null) return Json(new { success = false, message = error });

        return Json(new
        {
            success = true,
            answered = answer.Outcome == AssistantOutcomes.Answered,
            reply = answer.Reply,
            contactShop = answer.ContactShop,
            limit = answer.Limit,
            remaining = answer.Remaining,
            products = answer.Products.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                price = p.Price.ToString("N0", Money.Vi) + "đ",
                oldPrice = p.OldPrice is { } old ? old.ToString("N0", Money.Vi) + "đ" : null,
                image = ImageUrl.Resolve(p.ImageUrl),
                url = $"/Products/Detail?id={p.Id}",
                preOrder = p.IsPreOrder
            })
        });
    }

    private static List<AssistantTurnDto>? ParseHistory(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > 20_000) return null;
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<List<AssistantTurnDto>>(json, System.Text.Json.JsonSerializerOptions.Web);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;   // hỏng thì trả lời như câu đầu tiên
        }
    }
}
