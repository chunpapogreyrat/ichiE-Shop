using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IProductCommentService
{
    /// <summary>Bình luận gốc đang hiện (mới nhất trước) kèm trả lời (cũ trước). <paramref name="viewerId"/> = người đang xem, null nếu chưa đăng nhập.</summary>
    Task<PagedResult<ProductCommentDto>> GetByProductAsync(int productId, int page, int pageSize, string? viewerId);

    /// <summary>Gửi bình luận / trả lời. Tên lấy từ tài khoản; <paramref name="isShop"/> do vai trò trong token quyết định.</summary>
    Task<ProductCommentDto> CreateAsync(string userId, bool isShop, int productId, CreateProductCommentDto dto);

    /// <summary>Người viết tự xóa bình luận của mình (kèm các trả lời). false = không có hoặc không phải của người này.</summary>
    Task<bool> DeleteOwnAsync(string userId, int productId, int id);

    Task<PagedResult<ProductCommentAdminDto>> GetPagedAdminAsync(ProductCommentQueryParams query);

    /// <summary>Ẩn / hiện ("Hidden" | "Approved"). Ẩn bình luận gốc thì cả cuộc trò chuyện không còn hiện với khách.</summary>
    Task<bool> SetStatusAsync(int id, string status);
}
