using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BannersController : ControllerBase
{
    private readonly IBannerService _service;
    public BannersController(IBannerService service) => _service = service;

    /// <summary>Banner đang bật, sắp theo Position — công khai, dùng cho slider trang chủ.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IReadOnlyList<BannerDto>))]
    public async Task<ActionResult<IReadOnlyList<BannerDto>>> GetActive() => Ok(await _service.GetActiveAsync());

    /// <summary>Toàn bộ banner kể cả đang tắt — cho trang quản trị.</summary>
    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("all")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IReadOnlyList<BannerDto>))]
    public async Task<ActionResult<IReadOnlyList<BannerDto>>> GetAll() => Ok(await _service.GetAllAsync());

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BannerDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BannerDto>> Get(int id)
    {
        var dto = await _service.GetByIdAsync(id);
        return dto is null ? NotFound() : Ok(dto);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost]
    [RequestSizeLimit(ImageUploadPolicy.MaxSizeBytes + 1024)]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(BannerDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BannerDto>> Create(
        IFormFile? file, [FromForm] string? alt, [FromForm] string? linkUrl,
        [FromForm] int position = 0, [FromForm] bool isActive = true)
    {
        if (file is null || file.Length == 0)
            throw new BusinessException("Chưa chọn file ảnh.");

        await using var stream = file.OpenReadStream();
        var created = await _service.CreateAsync(stream, file.ContentType, alt, linkUrl, position, isActive);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}")]
    [RequestSizeLimit(ImageUploadPolicy.MaxSizeBytes + 1024)]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BannerDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BannerDto>> Update(
        int id, IFormFile? file, [FromForm] string? alt, [FromForm] string? linkUrl,
        [FromForm] int position = 0, [FromForm] bool isActive = true)
    {
        Stream? stream = null;
        try
        {
            if (file is not null && file.Length > 0) stream = file.OpenReadStream();
            var updated = await _service.UpdateAsync(id, alt, linkUrl, position, isActive, stream, file?.ContentType);
            return updated is null ? NotFound() : Ok(updated);
        }
        finally
        {
            if (stream is not null) await stream.DisposeAsync();
        }
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
        => await _service.DeleteAsync(id) ? Ok() : NotFound();
}
