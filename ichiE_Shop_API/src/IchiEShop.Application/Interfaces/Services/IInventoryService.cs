using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Kho (Sprint C4, CNPM FR-10): nhập kho, điều chỉnh tồn kho, lịch sử thay đổi.</summary>
public interface IInventoryService
{
    Task<PagedResult<StockMovementDto>> GetMovementsAsync(StockMovementQuery query);
    Task<StockMovementDto> ImportAsync(StockImportDto dto, string? actor);
    Task<StockMovementDto> AdjustAsync(StockAdjustDto dto, string? actor);
}
