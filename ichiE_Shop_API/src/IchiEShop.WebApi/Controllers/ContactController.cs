using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

[ApiController]
[Route("api/contact")]
public class ContactController : ControllerBase
{
    private readonly IContactService _service;
    public ContactController(IContactService service) => _service = service;

    [HttpPost]
    public async Task<ActionResult<ContactRequestDto>> Create([FromBody] CreateContactDto dto)
        => Ok(await _service.CreateAsync(dto));

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("admin")]
    public async Task<ActionResult<PagedResult<ContactRequestDto>>> GetAdminList([FromQuery] ContactQueryParams query)
        => Ok(await _service.GetPagedAsync(query));

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("admin/{id:int}")]
    public async Task<ActionResult<ContactRequestDto>> GetAdminDetail(int id)
    {
        var c = await _service.GetByIdAsync(id);
        return c is null ? NotFound() : Ok(c);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<ContactRequestDto>> UpdateStatus(int id, [FromBody] UpdateContactStatusDto dto)
    {
        var updated = await _service.UpdateStatusAsync(id, dto.Status);
        return updated is null ? NotFound() : Ok(updated);
    }
}
