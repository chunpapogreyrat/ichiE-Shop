using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Kiểm duyệt đánh giá (Sprint C2) — tách khỏi ReviewsController vì route kia gắn với một sản phẩm.</summary>
[ApiController]
[Route("api/reviews")]
[Authorize(Roles = "Admin,Staff")]
public class ReviewsAdminController : ControllerBase
{
    private readonly IReviewService _service;
    public ReviewsAdminController(IReviewService service) => _service = service;

    [HttpGet("admin")]
    public async Task<ActionResult<PagedResult<ReviewAdminDto>>> GetPaged([FromQuery] ReviewQueryParams query)
        => Ok(await _service.GetPagedAdminAsync(query));

    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<ReviewAdminDto>> SetStatus(int id, [FromBody] SetReviewStatusDto dto)
    {
        var r = await _service.SetStatusAsync(id, dto.Status);
        return r is null ? NotFound() : Ok(r);
    }
}
