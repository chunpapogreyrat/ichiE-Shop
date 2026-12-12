using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Bình luận / hỏi đáp dưới sản phẩm. Đọc công khai; gửi và xóa cần đăng nhập; Admin/Staff gửi thì hiện là shop.</summary>
[ApiController]
[Route("api/products/{productId:int}/comments")]
public class ProductCommentsController : ControllerBase
{
    private readonly IProductCommentService _service;
    public ProductCommentsController(IProductCommentService service) => _service = service;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductCommentDto>>> GetByProduct(int productId, int page = 1, int pageSize = 10)
        => Ok(await _service.GetByProductAsync(productId, page, pageSize, UserId));

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ProductCommentDto>> Create(int productId, [FromBody] CreateProductCommentDto input)
    {
        if (UserId is not { } userId) return Unauthorized();
        var isShop = User.IsInRole("Admin") || User.IsInRole("Staff");
        return Ok(await _service.CreateAsync(userId, isShop, productId, input));
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int productId, int id)
    {
        if (UserId is not { } userId) return Unauthorized();
        return await _service.DeleteOwnAsync(userId, productId, id) ? NoContent() : NotFound();
    }
}

/// <summary>Quản trị bình luận: danh sách theo cuộc trò chuyện, ẩn / hiện. Shop trả lời bằng route của sản phẩm ở trên.</summary>
[ApiController]
[Route("api/comments")]
[Authorize(Roles = "Admin,Staff")]
public class ProductCommentsAdminController : ControllerBase
{
    private readonly IProductCommentService _service;
    public ProductCommentsAdminController(IProductCommentService service) => _service = service;

    [HttpGet("admin")]
    public async Task<ActionResult<PagedResult<ProductCommentAdminDto>>> GetPaged([FromQuery] ProductCommentQueryParams query)
        => Ok(await _service.GetPagedAdminAsync(query));

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, [FromBody] SetReviewStatusDto dto)
        => await _service.SetStatusAsync(id, dto.Status) ? Ok(new { id, dto.Status }) : NotFound();
}
