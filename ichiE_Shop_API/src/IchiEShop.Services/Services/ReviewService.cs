using IchiEShop.UserDirectory;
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

        // Bản sao tài khoản ở Core luôn có người đang đăng nhập (SessionValidator thêm từ token nếu sự kiện chưa tới).
        var user = await _uow.Repository<UserAccount>().Entities.AsNoTracking().FirstAsync(u => u.Id == userId);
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
        await _uow.Repository<Review>().InsertAsync(review, saveChanges: false);
        await AdjustProductStatsAsync(review.ProductId, review.Rating, +1);
        await _uow.SaveChangesAsync();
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

    // ---- Kiểm duyệt (Sprint C2) ----

    public const string Approved = "Approved";
    public const string Hidden = "Hidden";

    public async Task<PagedResult<ReviewAdminDto>> GetPagedAdminAsync(ReviewQueryParams query)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var q = _uow.Repository<Review>().Entities.AsNoTracking().Include(r => r.Product).AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Status)) q = q.Where(r => r.Status == query.Status);
        if (query.Rating is >= 1 and <= 5) q = q.Where(r => r.Rating == query.Rating);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(r => (r.Content != null && r.Content.Contains(term)) || (r.AuthorName != null && r.AuthorName.Contains(term))
                             || r.Product.Name.Contains(term));
        }
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Skip((page - 1) * size).Take(size)
            .Select(r => new ReviewAdminDto
            {
                Id = r.Id, ProductId = r.ProductId, ProductName = r.Product.Name, AuthorName = r.AuthorName,
                Rating = r.Rating, Content = r.Content, Status = r.Status, CreatedAt = r.CreatedAt
            }).ToListAsync();
        return new PagedResult<ReviewAdminDto> { Items = items, Page = page, PageSize = size, TotalItems = total };
    }

    public async Task<ReviewAdminDto?> SetStatusAsync(int id, string status)
    {
        var target = string.Equals(status, Approved, StringComparison.OrdinalIgnoreCase) ? Approved
                   : string.Equals(status, Hidden, StringComparison.OrdinalIgnoreCase) ? Hidden
                   : throw new BusinessException("Trạng thái đánh giá không hợp lệ.");

        var review = await _uow.Repository<Review>().Entities.Include(r => r.Product).FirstOrDefaultAsync(r => r.Id == id);
        if (review is null) return null;

        if (review.Status != target)
        {
            // Chỉ đánh giá đang hiện mới được tính vào điểm sản phẩm: ẩn → trừ ra, hiện lại → cộng vào.
            if (review.Status == Approved) await AdjustProductStatsAsync(review.ProductId, review.Rating, -1);
            if (target == Approved) await AdjustProductStatsAsync(review.ProductId, review.Rating, +1);
            review.Status = target;
            await _uow.SaveChangesAsync();
        }
        return new ReviewAdminDto
        {
            Id = review.Id, ProductId = review.ProductId, ProductName = review.Product.Name, AuthorName = review.AuthorName,
            Rating = review.Rating, Content = review.Content, Status = review.Status, CreatedAt = review.CreatedAt
        };
    }

    /// <summary>
    /// Cập nhật điểm trung bình + số lượt đánh giá theo kiểu cộng dồn. Không tính lại từ đầu vì Rating/ReviewCount trong seed
    /// là số liệu mẫu của thiết kế (vd 159 lượt nhưng chưa có bản ghi) — tính lại sẽ làm gần như mọi sản phẩm về 0 sao.
    /// </summary>
    private async Task AdjustProductStatsAsync(int productId, int rating, int delta)
    {
        var p = await _uow.Repository<Product>().Entities.FirstOrDefaultAsync(x => x.Id == productId);
        if (p is null) return;
        var count = p.ReviewCount + delta;
        if (count <= 0)
        {
            p.ReviewCount = 0;
            p.Rating = 0;
            return;
        }
        var total = p.Rating * p.ReviewCount + rating * delta;
        p.ReviewCount = count;
        p.Rating = Math.Clamp(Math.Round(total / count, 2), 0m, 5m);
    }
}
