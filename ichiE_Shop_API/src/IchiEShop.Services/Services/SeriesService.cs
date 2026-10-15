using IchiEShop.Application.Common;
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
        var counts = await _uow.Repository<Product>().Entities.AsNoTracking()
            .Where(p => p.SeriesId != null)
            .GroupBy(p => p.SeriesId!.Value)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        return list.Select(s =>
        {
            var dto = s.ToDto();
            dto.ProductCount = counts.GetValueOrDefault(s.Id);
            return dto;
        }).ToList();
    }

    public async Task<SeriesDto?> GetByIdAsync(int id)
    {
        var s = await _uow.Repository<Series>().Entities.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        return s?.ToDto();
    }

    public async Task<SeriesDto> CreateAsync(SaveSeriesDto dto)
    {
        var slug = dto.Slug.Trim();
        if (await _uow.Repository<Series>().Entities.AnyAsync(x => x.Slug == slug))
            throw new BusinessException("Slug đã tồn tại.");

        var entity = new Series();
        Apply(entity, dto, slug);
        await _uow.Repository<Series>().InsertAsync(entity);
        return entity.ToDto();
    }

    public async Task<SeriesDto?> UpdateAsync(int id, SaveSeriesDto dto)
    {
        var entity = await _uow.Repository<Series>().Entities.FirstOrDefaultAsync(x => x.Id == id);
        if (entity is null) return null;

        var slug = dto.Slug.Trim();
        if (await _uow.Repository<Series>().Entities.AnyAsync(x => x.Slug == slug && x.Id != id))
            throw new BusinessException("Slug đã tồn tại.");

        Apply(entity, dto, slug);
        await _uow.SaveChangesAsync();
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _uow.Repository<Series>().Entities.FirstOrDefaultAsync(x => x.Id == id);
        if (entity is null) return false;

        // IgnoreQueryFilters: sản phẩm đã xóa mềm vẫn giữ khóa ngoại tới series.
        if (await _uow.Repository<Product>().Entities.IgnoreQueryFilters().AnyAsync(p => p.SeriesId == id))
            throw new BusinessException("Không thể xóa series đang có sản phẩm. Hãy chuyển sản phẩm sang series khác hoặc tạm ẩn.");

        await _uow.Repository<Series>().DeleteAsync(entity);
        return true;
    }

    private static void Apply(Series e, SaveSeriesDto d, string slug)
    {
        e.Name = d.Name.Trim();
        e.Slug = slug;
        e.Icon = string.IsNullOrWhiteSpace(d.Icon) ? null : d.Icon.Trim();
        e.IsActive = d.IsActive;
    }
}
