using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Danh sách yêu thích của chính người đăng nhập.</summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class WishlistController : ControllerBase
{
    private readonly IWishlistService _service;
    public WishlistController(IWishlistService service) => _service = service;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetMine()
        => UserId is { } uid ? Ok(await _service.GetProductsAsync(uid)) : Unauthorized();

    [HttpGet("ids")]
    public async Task<ActionResult<IReadOnlyList<int>>> GetIds()
        => UserId is { } uid ? Ok(await _service.GetProductIdsAsync(uid)) : Unauthorized();

    [HttpPut("{productId:int}")]
    public async Task<IActionResult> Add(int productId)
    {
        if (UserId is not { } uid) return Unauthorized();
        await _service.AddAsync(uid, productId);
        return Ok();
    }

    [HttpDelete("{productId:int}")]
    public async Task<IActionResult> Remove(int productId)
    {
        if (UserId is not { } uid) return Unauthorized();
        await _service.RemoveAsync(uid, productId);   // xóa idempotent: không có trong danh sách vẫn là 200
        return Ok();
    }
}
