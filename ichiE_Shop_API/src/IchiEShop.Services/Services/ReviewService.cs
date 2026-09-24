using IchiEShop.Application.Common;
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

    public async Task<ReviewEligibilityDto> CheckEligibilityAsync(string userId, int productId)
    {
        var reason = await GetBlockingReasonAsync(userId, productId);
        return new ReviewEligibilityDto { CanReview = reason is null, Reason = reason };
    }

    public async Task<ReviewDto> CreateAsync(string userId, CreateReviewDto dto)
    {
        if (dto.Rating is < 1 or > 5) throw new BusinessException("Số sao phải từ 1 đến 5.");
        var content = dto.Content?.Trim() ?? string.Empty;
        if (content.Length < 3) throw new BusinessException("Nội dung đánh giá quá ngắn.");

        var reason = await GetBlockingReasonAsync(userId, dto.ProductId);
        if (reason is not null) throw new BusinessException(reason);

        var user = await _uow.Repository<ApplicationUser>().Entities.AsNoTracking().FirstAsync(u => u.Id == userId);
        var review = new Review
        {
            ProductId = dto.ProductId,
            UserId = userId,
            AuthorName = string.IsNullOrWhiteSpace(user.FullName) ? user.UserName : user.FullName!.Trim(),
            Rating = dto.Rating,
            Content = content,
            Status = "Approved",   // hiện ngay; admin ẩn/hiện ở trang kiểm duyệt đánh giá (Sprint C2)
            CreatedAt = DateTime.UtcNow
        };
        await _uow.Repository<Review>().InsertAsync(review);
        return review.ToDto();
    }

    /// <returns>Lý do không được đánh giá, hoặc null nếu được.</returns>
    private async Task<string?> GetBlockingReasonAsync(string userId, int productId)
    {
        if (!await _uow.Repository<Product>().Entities.AnyAsync(p => p.Id == productId))
            return "Sản phẩm không tồn tại.";

        // Kể cả đánh giá đã bị ẩn (Status khác Approved) vẫn tính là "đã đánh giá" — không cho gửi lại để lách kiểm duyệt.
        if (await _uow.Repository<Review>().Entities.AnyAsync(r => r.ProductId == productId && r.UserId == userId))
            return "Bạn đã đánh giá sản phẩm này rồi.";

        var purchased = await _uow.Repository<OrderItem>().Entities.AnyAsync(i =>
            i.ProductId == productId && i.Order.UserId == userId && i.Order.OrderStatus == "Completed");
        return purchased ? null : "Chỉ khách đã mua và nhận sản phẩm này mới được đánh giá.";
    }
}
