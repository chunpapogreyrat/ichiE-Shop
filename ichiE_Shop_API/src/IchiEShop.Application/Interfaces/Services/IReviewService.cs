using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IReviewService
{
    Task<IReadOnlyList<ReviewDto>> GetByProductAsync(int productId);
    Task<ReviewDto> CreateAsync(CreateReviewDto dto);
}
