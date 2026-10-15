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
    /// <param name="changedBy">Người thao tác ghi vào lịch sử đơn (vd "Admin ichiE (Admin)") — R7.</param>
    Task<OrderDto?> UpdateStatusAsync(string orderCode, string newStatus, string? note, string? changedBy = null);

    /// <summary>
    /// Admin/Staff xác nhận đã nhận tiền (chuyển khoản/ví/COD đã thu) → PaymentStatus = Paid, ghi lịch sử (R8).
    /// Null nếu không có đơn; BusinessException nếu đơn đã hủy hoặc đã thanh toán.
    /// </summary>
    Task<OrderDto?> ConfirmPaymentAsync(string orderCode, string? note, string? changedBy);

    /// <summary>
    /// Khách tự hủy đơn của chính mình khi còn <c>Pending</c>. Trả null nếu không có đơn nào khớp mã + chủ sở hữu
    /// (không phân biệt "không tồn tại" và "của người khác" để không lộ thông tin).
    /// </summary>
    Task<OrderDto?> CancelByCustomerAsync(string orderCode, string userId, string? reason);
}
