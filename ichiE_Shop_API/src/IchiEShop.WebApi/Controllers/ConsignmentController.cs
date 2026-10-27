using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

[ApiController]
[Route("api/consignment")]
public class ConsignmentController : ControllerBase
{
    private readonly IConsignmentService _service;
    public ConsignmentController(IConsignmentService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ConsignmentItemDto>>> GetSelling()
        => Ok(await _service.GetSellingAsync());

    /// <summary>Hàng cũ (Chợ 2nd đang bán) của một sản phẩm theo slug — công khai.</summary>
    [HttpGet("used-options")]
    public async Task<ActionResult<IReadOnlyList<UsedOptionDto>>> GetUsedOptions([FromQuery] string slug)
        => Ok(await _service.GetUsedOptionsAsync(slug));

    [HttpPost("submit")]
    public async Task<ActionResult<ConsignmentItemDto>> Submit([FromBody] SubmitConsignmentDto dto)
        => Ok(await _service.SubmitAsync(dto));

    /// <summary>Gửi món ký gửi kèm ảnh — nhận multipart: các trường của form + tối đa 6 file ảnh ("files"), mỗi ảnh ≤ 5MB (R15).</summary>
    [HttpPost("submit-form")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(IchiEShop.Application.Common.SubmissionImages.MaxCount * IchiEShop.Application.Common.ImageUploadPolicy.MaxSizeBytes + 64 * 1024)]
    public async Task<ActionResult> SubmitForm([FromForm] SubmitConsignmentDto dto, [FromForm] List<IFormFile>? files)
    {
        var streams = new List<Stream>();
        try
        {
            var images = (files ?? new()).Where(f => f.Length > 0).Select(f =>
            {
                var st = f.OpenReadStream();
                streams.Add(st);
                return new IchiEShop.Application.Common.UploadedImage(st, f.ContentType, f.Length);
            }).ToList();
            return Ok(await _service.SubmitAsync(dto, images));
        }
        finally
        {
            foreach (var st in streams) await st.DisposeAsync();
        }
    }


    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("admin")]
    public async Task<ActionResult<PagedResult<ConsignmentAdminDto>>> GetAdminList([FromQuery] ConsignmentQueryParams query)
        => Ok(await _service.GetPagedAdminAsync(query));

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("admin/{id:int}")]
    public async Task<ActionResult<ConsignmentAdminDto>> GetAdminDetail(int id)
    {
        var item = await _service.GetAdminByIdAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}/pricing")]
    public async Task<ActionResult<ConsignmentAdminDto>> SetPricing(int id, [FromBody] ApproveConsignmentDto dto)
    {
        var updated = await _service.ApproveAsync(id, dto.UsedPrice, dto.BaseProductSlug);
        return updated is null ? NotFound() : Ok(updated);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<ConsignmentAdminDto>> UpdateStatus(int id, [FromBody] UpdateConsignmentStatusDto dto)
    {
        var updated = await _service.UpdateStatusAsync(id, dto.Status);
        return updated is null ? NotFound() : Ok(updated);
    }
}
