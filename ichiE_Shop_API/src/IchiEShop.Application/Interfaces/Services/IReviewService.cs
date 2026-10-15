using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IReviewService
{
    Task<IReadOnlyList<ReviewDto>> GetByProductAsync(int productId);

    /// <summary>
    /// Gửi đánh giá. Chỉ khách ĐÃ MUA và ĐÃ NHẬN sản phẩm (có đơn <c>Completed</c> chứa sản phẩm đó) và mỗi khách
    /// chỉ đánh giá một lần cho mỗi sản phẩm. Tên hiển thị lấy từ tài khoản, không nhận từ client.
    /// </summary>
    Task<ReviewDto> CreateAsync(string userId, CreateReviewDto dto);

    Task<ReviewEligibilityDto> CheckEligibilityAsync(string userId, int productId);

    // ---- Kiểm duyệt (Sprint C2, CNPM FR-08/FR-12) ----
    Task<IchiEShop.Application.DTOs.Common.PagedResult<ReviewAdminDto>> GetPagedAdminAsync(ReviewQueryParams query);
    /// <summary>Ẩn/hiện đánh giá ("Approved" | "Hidden"), cập nhật điểm trung bình + số lượt đánh giá của sản phẩm.</summary>
    Task<ReviewAdminDto?> SetStatusAsync(int id, string status);
}
