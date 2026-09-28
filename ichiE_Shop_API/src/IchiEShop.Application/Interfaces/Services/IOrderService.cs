using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;

namespace IchiEShop.Application.Interfaces.Services;

public interface IOrderService
{
    Task<OrderDto> CreateAsync(CreateOrderDto dto);
    Task<OrderDto?> GetByCodeAsync(string orderCode);
    Task<IReadOnlyList<OrderSummaryDto>> GetByUserAsync(string userId);
    Task<PagedResult<OrderAdminListDto>> GetPagedAsync(OrderQueryParams query);
    Task<OrderDto?> UpdateStatusAsync(string orderCode, string newStatus, string? note);

    /// <summary>
    /// Khách tự hủy đơn của chính mình khi còn <c>Pending</c>. Trả null nếu không có đơn nào khớp mã + chủ sở hữu
    /// (không phân biệt "không tồn tại" và "của người khác" để không lộ thông tin).
    /// </summary>
    Task<OrderDto?> CancelByCustomerAsync(string orderCode, string userId, string? reason);
}
