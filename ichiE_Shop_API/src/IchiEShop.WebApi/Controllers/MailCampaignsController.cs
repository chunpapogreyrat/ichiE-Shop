using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Chiến dịch thư quảng cáo. Soạn/xem trước/gửi thử: Admin + Staff; bấm gửi hàng loạt và dừng: chỉ Admin.</summary>
[ApiController]
[Route("api/mail-campaigns")]
[Authorize(Roles = "Admin,Staff")]
public class MailCampaignsController : ControllerBase
{
    private readonly IMailCampaignService _service;
    public MailCampaignsController(IMailCampaignService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<MailCampaignDto>>> GetPaged([FromQuery] MailCampaignQueryParams query)
        => Ok(await _service.GetPagedAsync(query));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MailCampaignDto>> Get(int id)
    {
        var c = await _service.GetByIdAsync(id);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpPost]
    public async Task<ActionResult<MailCampaignDto>> Create([FromBody] SaveMailCampaignDto dto)
        => Ok(await _service.CreateAsync(dto, User.FindFirstValue(ClaimTypes.NameIdentifier)));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<MailCampaignDto>> Update(int id, [FromBody] SaveMailCampaignDto dto)
    {
        var c = await _service.UpdateAsync(id, dto);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
        => await _service.DeleteAsync(id) ? Ok(new { deleted = true }) : NotFound();

    /// <summary>Xem trước nội dung đang soạn (chưa cần lưu).</summary>
    [HttpPost("preview")]
    public async Task<ActionResult<MailPreviewDto>> Preview([FromBody] SaveMailCampaignDto dto)
        => Ok(await _service.PreviewAsync(dto));

    [HttpPost("{id:int}/test")]
    public async Task<IActionResult> SendTest(int id, [FromBody] TestMailCampaignDto dto)
    {
        await _service.SendTestAsync(id, dto.Email);
        return Ok(new { sent = true });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/start")]
    public async Task<ActionResult<MailCampaignDto>> Start(int id)
    {
        var c = await _service.StartAsync(id);
        return c is null ? NotFound() : Ok(c);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<MailCampaignDto>> Cancel(int id)
    {
        var c = await _service.CancelAsync(id);
        return c is null ? NotFound() : Ok(c);
    }
}
