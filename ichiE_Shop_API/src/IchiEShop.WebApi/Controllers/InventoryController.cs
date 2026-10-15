using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Kho (Sprint C4, CNPM FR-10): lịch sử thay đổi tồn kho, nhập kho, điều chỉnh.</summary>
[ApiController]
[Route("api/inventory")]
[Authorize(Roles = "Admin,Staff")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _service;
    public InventoryController(IInventoryService service) => _service = service;

    [HttpGet("movements")]
    public async Task<ActionResult<PagedResult<StockMovementDto>>> GetMovements([FromQuery] StockMovementQuery query)
        => Ok(await _service.GetMovementsAsync(query));

    [HttpPost("import")]
    public async Task<ActionResult<StockMovementDto>> Import([FromBody] StockImportDto dto)
        => Ok(await _service.ImportAsync(dto, ActorName()));

    [HttpPost("adjust")]
    public async Task<ActionResult<StockMovementDto>> Adjust([FromBody] StockAdjustDto dto)
        => Ok(await _service.AdjustAsync(dto, ActorName()));

    private string ActorName()
    {
        var name = User.FindFirstValue("fullName");
        if (string.IsNullOrWhiteSpace(name)) name = User.Identity?.Name;
        return $"{name} ({(User.IsInRole("Admin") ? "Admin" : "Staff")})";
    }
}
