using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Trang tĩnh (CNPM FR-12): khách đọc trang đang bật; Admin/Staff soạn, bật/tắt, sắp thứ tự.</summary>
[ApiController]
[Route("api/pages")]
public class PagesController : ControllerBase
{
    private readonly IStaticPageService _service;
    public PagesController(IStaticPageService service) => _service = service;

    /// <summary>Danh sách trang đang bật (không kèm nội dung) — chân trang, mục "trang khác".</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StaticPageDto>>> GetPublished() => Ok(await _service.GetPublishedAsync());

    [HttpGet("{slug}")]
    public async Task<ActionResult<StaticPageDto>> GetBySlug(string slug)
    {
        var page = await _service.GetPublishedBySlugAsync(slug);
        return page is null ? NotFound() : Ok(page);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("admin")]
    public async Task<ActionResult<IReadOnlyList<StaticPageDto>>> GetAll() => Ok(await _service.GetAllAsync());

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("admin/{id:int}")]
    public async Task<ActionResult<StaticPageDto>> Get(int id)
    {
        var page = await _service.GetByIdAsync(id);
        return page is null ? NotFound() : Ok(page);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost]
    public async Task<ActionResult<StaticPageDto>> Create([FromBody] SaveStaticPageDto dto)
    {
        var created = await _service.CreateAsync(dto, ActorName());
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<StaticPageDto>> Update(int id, [FromBody] SaveStaticPageDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto, ActorName());
        return updated is null ? NotFound() : Ok(updated);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => await _service.DeleteAsync(id) ? Ok() : NotFound();

    private string ActorName()
    {
        var name = User.FindFirstValue("fullName");
        if (string.IsNullOrWhiteSpace(name)) name = User.Identity?.Name;
        return $"{name} ({(User.IsInRole("Admin") ? "Admin" : "Staff")})";
    }
}
