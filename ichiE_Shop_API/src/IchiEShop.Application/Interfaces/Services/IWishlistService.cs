using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Danh sách yêu thích của khách, theo <c>userId</c> từ token.</summary>
public interface IWishlistService
{
    /// <summary>Sản phẩm yêu thích (mới thêm lên đầu), bỏ qua sản phẩm đã xóa mềm.</summary>
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(string userId);
    Task<IReadOnlyList<int>> GetProductIdsAsync(string userId);
    /// <summary>Thêm (idempotent). Ném BusinessException nếu sản phẩm không tồn tại.</summary>
    Task AddAsync(string userId, int productId);
    /// <returns>false nếu sản phẩm không nằm trong danh sách.</returns>
    Task<bool> RemoveAsync(string userId, int productId);
}
