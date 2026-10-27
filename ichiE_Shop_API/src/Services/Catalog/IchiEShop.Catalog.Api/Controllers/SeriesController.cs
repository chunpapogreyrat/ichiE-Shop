using Microsoft.AspNetCore.Authorization;
using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.Catalog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SeriesController : ControllerBase
{
    private readonly ISeriesService _service;
    public SeriesController(ISeriesService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SeriesDto>>> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SeriesDto>> Get(int id)
    {
        var dto = await _service.GetByIdAsync(id);
        return dto is null ? NotFound() : Ok(dto);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost]
    public async Task<ActionResult<SeriesDto>> Create([FromBody] SaveSeriesDto dto)
    {
        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<SeriesDto>> Update(int id, [FromBody] SaveSeriesDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => await _service.DeleteAsync(id) ? Ok() : NotFound();
}
