using System.Security.Claims;
using IchiEShop.Inventory.Application.DTOs;
using IchiEShop.Inventory.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.Inventory.Api.Controllers;

/// <summary>Kho (Sprint C4, CNPM FR-10): lịch sử thay đổi tồn kho, nhập kho, điều chỉnh. Route giữ nguyên như Web API cũ.</summary>
[ApiController]
[Route("api/inventory")]
[Authorize(Roles = "Admin,Staff")]
public class InventoryController : ControllerBase
{
    private readonly StockService _service;
    public InventoryController(StockService service) => _service = service;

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

/// <summary>Nhà cung cấp (Admin/Staff — như Web API cũ). Route giữ nguyên.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Staff")]
public class SuppliersController : ControllerBase
{
    private readonly SupplierService _service;
    public SuppliersController(SupplierService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SupplierDto>>> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SupplierDto>> Get(int id)
    {
        var s = await _service.GetByIdAsync(id);
        return s is null ? NotFound() : Ok(s);
    }

    [HttpPost]
    public async Task<ActionResult<SupplierDto>> Create([FromBody] SaveSupplierDto dto)
    {
        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SupplierDto>> Update(int id, [FromBody] SaveSupplierDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => await _service.DeleteAsync(id) ? Ok() : NotFound();
}
