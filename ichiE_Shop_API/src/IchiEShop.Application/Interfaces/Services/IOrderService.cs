using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;

namespace IchiEShop.Application.Interfaces.Services;

public interface IOrderService
{
    Task<OrderDto> CreateAsync(CreateOrderDto dto);
    /// <summary>Chi tiết đơn theo mã — chỉ trả khi <paramref name="viewer"/> có quyền xem; ngược lại trả null (như không tồn tại, để không lộ mã đơn có thật).</summary>
    Task<OrderDto?> GetByCodeAsync(string orderCode, OrderViewer viewer);
    Task<IReadOnlyList<OrderSummaryDto>> GetByUserAsync(string userId);
    Task<PagedResult<OrderAdminListDto>> GetPagedAsync(OrderQueryParams query);
    Task<OrderDto?> UpdateStatusAsync(string orderCode, string newStatus, string? note);

    /// <summary>
    /// Khách tự hủy đơn của chính mình khi còn <c>Pending</c>. Trả null nếu không có đơn nào khớp mã + chủ sở hữu
    /// (không phân biệt "không tồn tại" và "của người khác" để không lộ thông tin).
    /// </summary>
    Task<OrderDto?> CancelByCustomerAsync(string orderCode, string userId, string? reason);
}
