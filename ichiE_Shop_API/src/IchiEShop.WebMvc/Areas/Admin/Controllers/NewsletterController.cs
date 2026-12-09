using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>
/// Thư quảng cáo: soạn chiến dịch (xem trước ngay khi gõ), gửi thử tới email của mình, bấm gửi hàng loạt cho người đã
/// xác nhận nhận tin (chỉ Admin), theo dõi tiến độ; danh sách người đăng ký.
/// </summary>
public class NewsletterController : AdminBaseController
{
    private readonly ApiClient _api;

    public static readonly (string Value, string Label)[] CampaignStatuses =
    {
        ("Draft", "Bản nháp"),
        ("Sending", "Đang gửi"),
        ("Completed", "Đã gửi xong"),
        ("Cancelled", "Đã dừng")
    };

    public static readonly (string Value, string Label)[] SubscriberStatuses =
    {
        ("Active", "Đang nhận tin"),
        ("Pending", "Chờ xác nhận"),
        ("Unsubscribed", "Đã hủy")
    };

    public NewsletterController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null)
    {
        var qs = $"api/mail-campaigns?page={page}&pageSize=20";
        if (!string.IsNullOrWhiteSpace(status)) qs += $"&status={Uri.EscapeDataString(status)}";
        ViewBag.Stats = await _api.GetAsync<NewsletterStatsDto>("api/newsletter/stats") ?? new NewsletterStatsDto();
        ViewBag.Status = status;
        ViewBag.StatusOptions = CampaignStatuses;
        return View(await _api.GetAsync<PagedResult<MailCampaignDto>>(qs) ?? new());
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Products = new List<MailCampaignProductDto>();
        return View(new SaveMailCampaignDto { CtaText = "Mua sắm ngay", CtaUrl = "/Products" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveMailCampaignDto vm)
    {
        vm.ProductIds ??= new();
        if (ModelState.IsValid)
        {
            var (ok, data, error) = await _api.PostAsync<MailCampaignDto>("api/mail-campaigns", vm);
            if (ok && data is not null)
            {
                TempData["Success"] = "Đã lưu bản nháp. Gửi thử cho mình xem trước khi gửi hàng loạt nhé.";
                return RedirectToAction(nameof(Detail), new { id = data.Id });
            }
            ModelState.AddModelError(string.Empty, error ?? "Không lưu được chiến dịch.");
        }
        ViewBag.Products = await ProductsOfAsync(vm.ProductIds);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _api.GetAsync<MailCampaignDto>($"api/mail-campaigns/{id}");
        if (c is null) return NotFound();
        if (c.Status != "Draft")
        {
            TempData["Error"] = "Chiến dịch đã bắt đầu gửi nên không sửa được.";
            return RedirectToAction(nameof(Detail), new { id });
        }
        ViewBag.Id = id;
        ViewBag.Products = c.Products;
        return View(new SaveMailCampaignDto
        {
            Subject = c.Subject, Eyebrow = c.Eyebrow, Title = c.Title, Intro = c.Intro, CouponCode = c.CouponCode,
            CouponNote = c.CouponNote, CtaText = c.CtaText, CtaUrl = c.CtaUrl, ProductIds = c.ProductIds,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SaveMailCampaignDto vm)
    {
        vm.ProductIds ??= new();
        if (ModelState.IsValid)
        {
            var (ok, _, error) = await _api.PutAsync<MailCampaignDto>($"api/mail-campaigns/{id}", vm);
            if (ok)
            {
                TempData["Success"] = "Đã lưu thay đổi.";
                return RedirectToAction(nameof(Detail), new { id });
            }
            ModelState.AddModelError(string.Empty, error ?? "Không lưu được chiến dịch.");
        }
        ViewBag.Id = id;
        ViewBag.Products = await ProductsOfAsync(vm.ProductIds);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int id)
    {
        var c = await _api.GetAsync<MailCampaignDto>($"api/mail-campaigns/{id}");
        if (c is null) return NotFound();
        var (_, preview, _) = await _api.PostAsync<MailPreviewDto>("api/mail-campaigns/preview", new SaveMailCampaignDto
        {
            Subject = c.Subject, Eyebrow = c.Eyebrow, Title = c.Title, Intro = c.Intro, CouponCode = c.CouponCode,
            CouponNote = c.CouponNote, CtaText = c.CtaText, CtaUrl = c.CtaUrl, ProductIds = c.ProductIds,
        });
        ViewBag.Preview = preview;
        ViewBag.Stats = await _api.GetAsync<NewsletterStatsDto>("api/newsletter/stats") ?? new NewsletterStatsDto();
        ViewBag.StatusOptions = CampaignStatuses;
        ViewBag.MyEmail = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        return View(c);
    }

    /// <summary>Xem trước trong lúc soạn (AJAX) — chưa cần lưu.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Preview(SaveMailCampaignDto vm)
    {
        vm.ProductIds ??= new();
        if (string.IsNullOrWhiteSpace(vm.Subject)) vm.Subject = "(chưa có tiêu đề)";
        if (string.IsNullOrWhiteSpace(vm.Title)) vm.Title = "(chưa có tiêu đề lớn)";
        var (ok, data, error) = await _api.PostAsync<MailPreviewDto>("api/mail-campaigns/preview", vm);
        return ok && data is not null
            ? Json(new { success = true, subject = data.Subject, html = data.Html })
            : Json(new { success = false, message = error ?? "Chưa xem trước được." });
    }

    /// <summary>Tìm sản phẩm để thêm vào thư (AJAX).</summary>
    [HttpGet]
    public async Task<IActionResult> ProductSearch(string? q)
    {
        var url = "api/products?page=1&pageSize=8";
        if (!string.IsNullOrWhiteSpace(q)) url += $"&search={Uri.EscapeDataString(q.Trim())}";
        var paged = await _api.GetAsync<PagedResult<ProductDto>>(url);
        return Json((paged?.Items ?? []).Select(p => new
        {
            id = p.Id,
            name = p.Name,
            price = p.SalePrice is { } s && s > 0 && s < p.Price ? s : p.Price,
            image = IchiEShop.WebMvc.Helpers.ImageUrl.Resolve(p.PrimaryImageUrl),
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTest(int id, string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            TempData["Error"] = "Nhập email nhận thư thử.";
        else
        {
            var (ok, _, error) = await _api.PostAsync<object>($"api/mail-campaigns/{id}/test", new { email = email.Trim() });
            TempData[ok ? "Success" : "Error"] = ok ? $"Đã gửi thư thử tới {email.Trim()}." : (error ?? "Không gửi được thư thử.");
        }
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Start(int id)
    {
        var (ok, data, error) = await _api.PostAsync<MailCampaignDto>($"api/mail-campaigns/{id}/start", new { });
        TempData[ok ? "Success" : "Error"] = ok
            ? $"Đã bắt đầu gửi tới {data?.TotalRecipients ?? 0} người nhận — hệ thống gửi dần trong nền, bạn có thể đóng trang."
            : (error ?? "Không bắt đầu gửi được.");
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Cancel(int id)
    {
        var (ok, _, error) = await _api.PostAsync<MailCampaignDto>($"api/mail-campaigns/{id}/cancel", new { });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã dừng chiến dịch — các thư chưa gửi sẽ không gửi nữa." : (error ?? "Không dừng được.");
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/mail-campaigns/{id}");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa bản nháp." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Tiến độ gửi (trang chi tiết tự hỏi mỗi vài giây khi đang gửi).</summary>
    [HttpGet]
    public async Task<IActionResult> Progress(int id)
    {
        var c = await _api.GetAsync<MailCampaignDto>($"api/mail-campaigns/{id}");
        return c is null ? NotFound() : Json(new { c.Status, c.TotalRecipients, c.Sent, c.Failed, c.Skipped, c.Pending });
    }

    // ───────────────────────── người đăng ký ─────────────────────────

    [HttpGet]
    public async Task<IActionResult> Subscribers(int page = 1, string? status = null, string? search = null)
    {
        var qs = $"api/newsletter/subscribers?page={page}&pageSize=20";
        if (!string.IsNullOrWhiteSpace(status)) qs += $"&status={Uri.EscapeDataString(status)}";
        if (!string.IsNullOrWhiteSpace(search)) qs += $"&search={Uri.EscapeDataString(search.Trim())}";
        ViewBag.Stats = await _api.GetAsync<NewsletterStatsDto>("api/newsletter/stats") ?? new NewsletterStatsDto();
        ViewBag.Status = status;
        ViewBag.Search = search;
        ViewBag.StatusOptions = SubscriberStatuses;
        return View(await _api.GetAsync<PagedResult<NewsletterSubscriberDto>>(qs) ?? new());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnsubscribeSubscriber(int id)
    {
        var (ok, _, error) = await _api.PostAsync<object>($"api/newsletter/subscribers/{id}/unsubscribe", new { });
        TempData[ok ? "Success" : "Error"] = ok ? "Đã hủy nhận tin cho địa chỉ này." : (error ?? "Không cập nhật được.");
        return RedirectToAction(nameof(Subscribers));
    }

    [HttpGet]
    public async Task<IActionResult> ExportSubscribers(string? status = null, string? search = null)
    {
        var items = await AdminExport.FetchAllAsync<NewsletterSubscriberDto>(_api,
            AdminExport.Url("api/newsletter/subscribers", ("status", status), ("search", search)));
        string label(string s) => SubscriberStatuses.FirstOrDefault(o => o.Value == s).Label ?? s;
        DateTime? vn(DateTime? d) => d.HasValue ? IchiEShop.WebMvc.Helpers.VnTime.ToVn(d.Value) : null;
        return AdminExport.Csv(this, "nguoi-dang-ky-nhan-tin",
            new[] { "Email", "Trạng thái", "Nguồn", "Ngày đăng ký", "Ngày xác nhận", "Ngày hủy" },
            items.Select(s => new object?[] { s.Email, label(s.Status), s.Source, vn(s.CreatedAt), vn(s.ConfirmedAt), vn(s.UnsubscribedAt) }));
    }

    private async Task<List<MailCampaignProductDto>> ProductsOfAsync(List<int> ids)
    {
        var list = new List<MailCampaignProductDto>();
        foreach (var id in ids.Distinct().Take(6))
        {
            var p = await _api.GetAsync<ProductDetailDto>($"api/products/{id}");
            if (p is not null)
                list.Add(new MailCampaignProductDto { Id = p.Id, Name = p.Name, Price = p.SalePrice is { } s && s > 0 && s < p.Price ? s : p.Price, ImageUrl = p.PrimaryImageUrl });
        }
        return list;
    }
}
