using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class ReviewService : IReviewService
{
    private readonly IUnitOfWork _uow;
    public ReviewService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<ReviewDto>> GetByProductAsync(int productId)
    {
        var list = await _uow.Repository<Review>().Entities.AsNoTracking()
            .Where(r => r.ProductId == productId && r.Status == "Approved")
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
        return list.Select(r => r.ToDto()).ToList();
    }

    public async Task<ReviewDto> CreateAsync(CreateReviewDto dto)
    {
        var review = new Review
        {
            ProductId = dto.ProductId,
            AuthorName = string.IsNullOrWhiteSpace(dto.AuthorName) ? "Ẩn danh" : dto.AuthorName.Trim(),
            Rating = Math.Clamp(dto.Rating, 1, 5),
            Content = dto.Content,
            Status = "Approved", // demo: hiện ngay; Phase 5 admin có thể kiểm duyệt
            CreatedAt = DateTime.UtcNow
        };
        await _uow.Repository<Review>().InsertAsync(review);
        return review.ToDto();
    }
}
