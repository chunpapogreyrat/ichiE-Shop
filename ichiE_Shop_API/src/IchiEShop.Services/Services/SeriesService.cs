using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class SeriesService : ISeriesService
{
    private readonly IUnitOfWork _uow;
    public SeriesService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<SeriesDto>> GetAllAsync()
    {
        var list = await _uow.Repository<Series>().Entities.AsNoTracking()
            .OrderBy(s => s.Name).ToListAsync();
        return list.Select(s => s.ToDto()).ToList();
    }

    public async Task<SeriesDto?> GetByIdAsync(int id)
    {
        var s = await _uow.Repository<Series>().Entities.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        return s?.ToDto();
    }
}
