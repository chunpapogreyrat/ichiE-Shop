using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>
/// Trợ lý AI trong khung chat — khách chưa đăng nhập cũng hỏi được. IP của khách do Web MVC gửi trong thân yêu cầu nên
/// đường dẫn này không mở ra Internet (Caddy chỉ chuyển <c>/uploads</c> về Gateway).
/// </summary>
[ApiController]
[Route("api/assistant")]
public class AssistantController : ControllerBase
{
    private readonly IAssistantService _service;
    public AssistantController(IAssistantService service) => _service = service;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <summary>Có bật không và khách còn bao nhiêu câu hôm nay. POST để IP không nằm trên đường dẫn / nhật ký.</summary>
    [HttpPost("status")]
    public async Task<ActionResult<AssistantStatusDto>> Status([FromBody] AssistantVisitorDto dto)
        => Ok(await _service.GetStatusAsync(UserId, dto.ClientIp));

    [HttpPost("ask")]
    public async Task<ActionResult<AssistantAnswerDto>> Ask([FromBody] AskAssistantDto dto, CancellationToken ct)
        => Ok(await _service.AskAsync(dto, UserId, ct));
}
