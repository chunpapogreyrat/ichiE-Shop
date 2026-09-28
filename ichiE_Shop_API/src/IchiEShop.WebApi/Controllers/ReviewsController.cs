using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

[ApiController]
[Route("api/products/{productId:int}/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _service;
    public ReviewsController(IReviewService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ReviewDto>>> GetByProduct(int productId)
        => Ok(await _service.GetByProductAsync(productId));

    // Khách hiện tại có được đánh giá sản phẩm này không (đã mua + chưa đánh giá) — để giao diện chọn hiện form hay hiện lý do.
    [Authorize]
    [HttpGet("eligibility")]
    public async Task<ActionResult<ReviewEligibilityDto>> GetEligibility(int productId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is null ? Unauthorized() : Ok(await _service.CheckEligibilityAsync(userId, productId));
    }

    // Phải đăng nhập, đã mua & nhận hàng, mỗi khách 1 đánh giá/sản phẩm (kiểm ở service).
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ReviewDto>> Create(int productId, [FromBody] CreateReviewDto input)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();

        input.ProductId = productId;
        var dto = await _service.CreateAsync(userId, input);
        return CreatedAtAction(nameof(GetByProduct), new { productId }, dto);
    }
}
