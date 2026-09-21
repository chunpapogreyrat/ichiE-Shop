using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface ISeriesService
{
    Task<IReadOnlyList<SeriesDto>> GetAllAsync();
    Task<SeriesDto?> GetByIdAsync(int id);
}
