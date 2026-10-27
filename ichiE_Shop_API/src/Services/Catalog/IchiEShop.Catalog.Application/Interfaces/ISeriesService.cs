using IchiEShop.Catalog.Application.DTOs;

namespace IchiEShop.Catalog.Application.Interfaces;

public interface ISeriesService
{
    Task<IReadOnlyList<SeriesDto>> GetAllAsync();
    Task<SeriesDto?> GetByIdAsync(int id);
    Task<SeriesDto> CreateAsync(SaveSeriesDto dto);
    Task<SeriesDto?> UpdateAsync(int id, SaveSeriesDto dto);
    /// <summary>Không xóa được khi còn sản phẩm (kể cả đã xóa mềm) — tạm ẩn thay vì xóa.</summary>
    Task<bool> DeleteAsync(int id);
}
