using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IDashboardService
{
    /// <param name="includeRevenue">Chỉ Admin được xem doanh thu; Staff nhận <c>null</c> ở các trường doanh thu.</param>
    /// <param name="asOf">Mốc "hiện tại" (mặc định UTC now) — cho phép test xác định.</param>
    Task<DashboardSummaryDto> GetSummaryAsync(bool includeRevenue, DateTime? asOf = null);

    /// <summary>Chỉ các bộ đếm việc chờ xử lý (nhẹ hơn <see cref="GetSummaryAsync"/>) — gọi ở mọi trang admin.</summary>
    Task<NotificationSummaryDto> GetNotificationsAsync();
}
