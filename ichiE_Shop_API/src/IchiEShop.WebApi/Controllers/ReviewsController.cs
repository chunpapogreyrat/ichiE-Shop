using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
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

    [HttpPost]
    public async Task<ActionResult<ReviewDto>> Create(int productId, [FromBody] CreateReviewDto input)
    {
        input.ProductId = productId;
        var dto = await _service.CreateAsync(input);
        return CreatedAtAction(nameof(GetByProduct), new { productId }, dto);
    }
}
