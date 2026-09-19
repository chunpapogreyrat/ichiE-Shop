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
}
