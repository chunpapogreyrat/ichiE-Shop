using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CouponsController : ControllerBase
{
    private readonly ICouponService _service;
    public CouponsController(ICouponService service) => _service = service;

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CouponDto>>> GetAll() => Ok(await _service.GetAllAsync());

    // Voucher khả dụng cho khách đã đăng nhập (trang cá nhân). Không có coupon gán riêng theo khách trong domain hiện tại.
    [Authorize]
    [HttpGet("available")]
    public async Task<ActionResult<IReadOnlyList<AvailableCouponDto>>> GetAvailable() => Ok(await _service.GetAvailableAsync());

    [HttpPost("validate")]
    public async Task<ActionResult<CouponValidationResult>> Validate([FromBody] ValidateCouponRequest request)
        => Ok(await _service.ValidateAsync(request.Code, request.Subtotal));

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CouponDto>> GetById(int id)
    {
        var c = await _service.GetByIdAsync(id);
        return c is null ? NotFound() : Ok(c);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost]
    public async Task<ActionResult<CouponDto>> Create([FromBody] CreateCouponDto dto)
    {
        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CouponDto>> Update(int id, [FromBody] UpdateCouponDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var ok = await _service.DeleteAsync(id);
        return ok ? Ok() : NotFound();
    }
}
