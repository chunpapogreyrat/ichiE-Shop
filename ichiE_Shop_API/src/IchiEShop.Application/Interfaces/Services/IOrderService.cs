using IchiEShop.Application.DTOs;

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
    /// Admin/Staff ghi nhận đã trả lại tiền cho đơn đã hủy mà khách đã thanh toán → PaymentStatus = Refunded, ghi lịch sử, gửi thư.
    /// Không tự chuyển tiền. Null nếu không có đơn; BusinessException nếu đơn chưa hủy, chưa nhận tiền, đã hoàn, hoặc thiếu ghi chú.
    /// </summary>
    Task<OrderDto?> MarkRefundedAsync(string orderCode, string? note, string? changedBy);

    /// <summary>
    /// Khách tự hủy đơn của chính mình khi còn <c>Pending</c>. Trả null nếu không có đơn nào khớp mã + chủ sở hữu
    /// (không phân biệt "không tồn tại" và "của người khác" để không lộ thông tin).
    /// </summary>
    Task<OrderDto?> CancelByCustomerAsync(string orderCode, string userId, string? reason);

    /// <summary>Saga đặt hàng (G3): Inventory đã giữ hàng cho đơn → ghi lịch sử. Gọi lặp cũng chỉ ghi một lần.</summary>
    Task OnStockReservedAsync(int orderId);

    /// <summary>Saga đặt hàng (G3): Inventory không đủ hàng → tự hủy đơn (hoàn coupon, lượt bán, món 2nd), ghi lý do và gửi thư báo khách.</summary>
    Task OnStockReservationFailedAsync(int orderId, string reason);

    /// <summary>Các đơn trả trước đã quá hạn mà chưa thanh toán (xem <see cref="IchiEShop.Application.Common.UnpaidOrderPolicy"/>), cũ nhất trước.</summary>
    Task<IReadOnlyList<int>> FindExpiredUnpaidAsync(int take = 50);

    /// <summary>Hủy một đơn quá hạn thanh toán, trả hàng về kho, gửi thư báo. False nếu đơn không còn thuộc diện (vừa trả tiền, vừa xử lý).</summary>
    Task<bool> CancelExpiredUnpaidAsync(int orderId);
}
