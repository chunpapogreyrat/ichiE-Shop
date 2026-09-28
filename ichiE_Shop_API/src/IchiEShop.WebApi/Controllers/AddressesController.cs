using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Sổ địa chỉ của chính người đăng nhập (object-level: luôn lọc theo UserId trong token).</summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AddressesController : ControllerBase
{
    private readonly IAddressService _service;
    public AddressesController(IAddressService service) => _service = service;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AddressDto>>> GetMine()
        => UserId is { } uid ? Ok(await _service.GetByUserAsync(uid)) : Unauthorized();

    [HttpPost]
    public async Task<ActionResult<AddressDto>> Create([FromBody] SaveAddressDto dto)
        => UserId is { } uid ? Ok(await _service.CreateAsync(uid, dto)) : Unauthorized();

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AddressDto>> Update(int id, [FromBody] SaveAddressDto dto)
    {
        if (UserId is not { } uid) return Unauthorized();
        var updated = await _service.UpdateAsync(uid, id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPut("{id:int}/default")]
    public async Task<ActionResult<AddressDto>> SetDefault(int id)
    {
        if (UserId is not { } uid) return Unauthorized();
        var updated = await _service.SetDefaultAsync(uid, id);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (UserId is not { } uid) return Unauthorized();
        return await _service.DeleteAsync(uid, id) ? Ok() : NotFound();
    }
}
