using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Đăng ký / xác nhận / hủy nhận thư quảng cáo (công khai) và danh sách người đăng ký (quản trị).</summary>
[ApiController]
[Route("api/newsletter")]
public class NewsletterController : ControllerBase
{
    private readonly INewsletterService _service;
    public NewsletterController(INewsletterService service) => _service = service;

    /// <summary>Luôn trả cùng một câu trả lời — không cho dò email nào đã đăng ký.</summary>
    [HttpPost("subscribe")]
    public async Task<IActionResult> Subscribe([FromBody] SubscribeNewsletterDto dto)
    {
        await _service.SubscribeAsync(dto.Email);
        return Ok(new { message = "Nếu địa chỉ hợp lệ, bạn sẽ nhận được thư xác nhận trong ít phút." });
    }

    [HttpPost("confirm")]
    public async Task<ActionResult<NewsletterConfirmResultDto>> Confirm([FromBody] NewsletterTokenDto dto)
        => Ok(await _service.ConfirmAsync(dto.Token));

    [HttpGet("subscription")]
    public async Task<ActionResult<NewsletterSubscriptionDto>> GetSubscription([FromQuery] string token)
    {
        var s = await _service.GetSubscriptionAsync(token);
        return s is null ? NotFound() : Ok(s);
    }

    [HttpPost("unsubscribe")]
    public async Task<IActionResult> Unsubscribe([FromBody] NewsletterTokenDto dto)
        => await _service.UnsubscribeAsync(dto.Token) ? Ok(new { unsubscribed = true }) : NotFound();

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("subscribers")]
    public async Task<ActionResult<PagedResult<NewsletterSubscriberDto>>> GetSubscribers([FromQuery] NewsletterSubscriberQueryParams query)
        => Ok(await _service.GetSubscribersAsync(query));

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost("subscribers/{id:int}/unsubscribe")]
    public async Task<IActionResult> AdminUnsubscribe(int id)
        => await _service.AdminUnsubscribeAsync(id) ? Ok(new { unsubscribed = true }) : NotFound();

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("stats")]
    public async Task<ActionResult<NewsletterStatsDto>> GetStats() => Ok(await _service.GetStatsAsync());
}
