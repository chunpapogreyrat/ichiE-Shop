using System.ComponentModel.DataAnnotations;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace IchiEShop.WebMvc.Controllers;

/// <summary>
/// Nhận thư quảng cáo: form ở chân trang (gửi thư xác nhận), trang xác nhận, trang hủy nhận tin và địa chỉ "hủy một chạm"
/// cho nút "Hủy đăng ký" của Gmail/Outlook (RFC 8058).
/// </summary>
public class NewsletterController : Controller
{
    private readonly ApiClient _api;
    public NewsletterController(ApiClient api) => _api = api;

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(RateLimits.PublicForms)]
    public async Task<IActionResult> Subscribe(string? email)
    {
        var address = email?.Trim();
        if (string.IsNullOrEmpty(address) || address.Length > 150 || !new EmailAddressAttribute().IsValid(address))
            return Json(new { success = false, message = "Vui lòng nhập email hợp lệ." });

        var (ok, _, error) = await _api.PostAsync<object>("api/newsletter/subscribe", new { email = address });
        return ok
            ? Json(new { success = true, message = "Đã gửi thư xác nhận — bạn mở hộp thư và bấm “Xác nhận đăng ký” nhé." })
            : Json(new { success = false, message = error ?? "Chưa đăng ký được, bạn thử lại sau nhé." });
    }

    [HttpGet]
    public async Task<IActionResult> Confirm(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return Result(Invalid);
        var (ok, data, _) = await _api.PostAsync<NewsletterConfirmResultDto>("api/newsletter/confirm", new { token });
        return Result((ok ? data?.Result : null) switch
        {
            NewsletterConfirmResultDto.Confirmed => new NewsletterResultVm("Đăng ký nhận tin thành công!",
                "Cảm ơn bạn! Từ giờ ichiE Shop sẽ gửi bạn thư về mô hình mới về, hàng Pre-order và mã giảm giá. Mỗi thư đều có liên kết hủy nhận tin.", true),
            NewsletterConfirmResultDto.AlreadyActive => new NewsletterResultVm("Bạn đã đăng ký rồi",
                "Địa chỉ này đã xác nhận nhận tin trước đó — không cần làm gì thêm.", true),
            NewsletterConfirmResultDto.Unsubscribed => new NewsletterResultVm("Liên kết đã hết hiệu lực",
                "Địa chỉ này đã hủy nhận tin sau khi đăng ký. Muốn nhận lại, bạn nhập email ở ô “Đăng ký nhận tin” cuối trang nhé.", false),
            _ => Invalid,
        });
    }

    [HttpGet]
    public async Task<IActionResult> Unsubscribe(string? token)
    {
        var sub = string.IsNullOrWhiteSpace(token) ? null
            : await _api.GetAsync<NewsletterSubscriptionDto>($"api/newsletter/subscription?token={Uri.EscapeDataString(token)}");
        if (sub is null) return Result(Invalid);
        ViewData["Title"] = "Hủy nhận tin";
        ViewData["MainClass"] = "order-success-page";
        ViewBag.Token = token;
        return View(sub);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Unsubscribe")]
    public async Task<IActionResult> UnsubscribePost(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return Result(Invalid);
        var (ok, _, _) = await _api.PostAsync<object>("api/newsletter/unsubscribe", new { token });
        return Result(ok
            ? new NewsletterResultVm("Đã hủy nhận tin",
                "Bạn sẽ không nhận thêm thư quảng cáo nào từ ichiE Shop. Thư về đơn hàng (xác nhận, giao hàng) vẫn gửi bình thường.", true)
            : Invalid);
    }

    /// <summary>
    /// Gmail/Outlook gọi POST tới đây khi khách bấm "Hủy đăng ký" cạnh tên người gửi (header List-Unsubscribe-Post) — không có
    /// cookie hay token CSRF nên bỏ kiểm tra antiforgery; mã trong liên kết (48 ký tự hex ngẫu nhiên) là thứ xác thực.
    /// Không giới hạn theo IP: yêu cầu đến từ máy chủ Google/Microsoft, nhiều khách dùng chung vài IP.
    /// </summary>
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> OneClick(string? token)
    {
        if (!string.IsNullOrWhiteSpace(token))
            await _api.PostAsync<object>("api/newsletter/unsubscribe", new { token });
        return Ok();
    }

    private static readonly NewsletterResultVm Invalid = new("Liên kết không hợp lệ",
        "Liên kết đã sai hoặc bị cắt mất một phần. Bạn mở lại đúng liên kết trong thư, hoặc liên hệ shop để được hỗ trợ.", false);

    private IActionResult Result(NewsletterResultVm vm)
    {
        ViewData["Title"] = vm.Title;
        ViewData["MainClass"] = "order-success-page";
        return View("Result", vm);
    }
}
