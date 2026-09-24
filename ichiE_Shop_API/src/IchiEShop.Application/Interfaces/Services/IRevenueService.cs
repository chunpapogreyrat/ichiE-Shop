using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IRevenueService
{
    /// <param name="months">Số tháng gần nhất (tính cả tháng hiện tại), 1–24.</param>
    /// <param name="asOf">Mốc "hiện tại" (mặc định UTC now) — cho phép test xác định.</param>
    Task<RevenueReportDto> GetReportAsync(int months = 12, DateTime? asOf = null);
}
