using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

[ApiController]
[Route("api/blog")]
public class BlogController : ControllerBase
{
    private readonly IBlogService _service;
    public BlogController(IBlogService service) => _service = service;

    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<BlogCategoryDto>>> GetCategories()
        => Ok(await _service.GetCategoriesAsync());

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BlogPostDto>>> GetPublished([FromQuery] string? category)
        => Ok(await _service.GetPublishedAsync(category));

    [HttpGet("{slug}")]
    public async Task<ActionResult<BlogPostDetailDto>> GetBySlug(string slug)
    {
        var post = await _service.GetBySlugAsync(slug);
        return post is null ? NotFound() : Ok(post);
    }

    [HttpPost("submit")]
    public async Task<ActionResult<BlogPostDto>> Submit([FromBody] SubmitBlogPostDto dto)
        => Ok(await _service.SubmitAsync(dto));

    /// <summary>Gửi bài viết cộng đồng kèm ảnh — nhận multipart: các trường của form + tối đa 6 file ảnh ("files"), mỗi ảnh ≤ 5MB (R15).</summary>
    [HttpPost("submit-form")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(IchiEShop.Application.Common.SubmissionImages.MaxCount * IchiEShop.Application.Common.ImageUploadPolicy.MaxSizeBytes + 64 * 1024)]
    public async Task<ActionResult> SubmitForm([FromForm] SubmitBlogPostDto dto, [FromForm] List<IFormFile>? files)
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
    public async Task<ActionResult<PagedResult<BlogAdminListDto>>> GetAdminList([FromQuery] BlogQueryParams query)
        => Ok(await _service.GetPagedAdminAsync(query));

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("admin/{id:int}")]
    public async Task<ActionResult<BlogAdminDetailDto>> GetAdminDetail(int id)
    {
        var post = await _service.GetAdminByIdAsync(id);
        return post is null ? NotFound() : Ok(post);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<BlogAdminDetailDto>> UpdateStatus(int id, [FromBody] UpdateBlogStatusDto dto)
    {
        var updated = await _service.UpdateStatusAsync(id, dto.Status);
        return updated is null ? NotFound() : Ok(updated);
    }
}
