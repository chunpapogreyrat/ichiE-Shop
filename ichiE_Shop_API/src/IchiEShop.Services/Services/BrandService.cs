using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class BrandService : IBrandService
{
    private readonly IUnitOfWork _uow;
    public BrandService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<BrandDto>> GetAllAsync()
    {
        var list = await _uow.Repository<Brand>().Entities.AsNoTracking()
            .OrderBy(b => b.Position).ThenBy(b => b.Id).ToListAsync();
        var counts = await _uow.Repository<Product>().Entities.AsNoTracking()
            .Where(p => p.BrandId != null)
            .GroupBy(p => p.BrandId!.Value)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        return list.Select(b =>
        {
            var dto = b.ToDto();
            dto.ProductCount = counts.GetValueOrDefault(b.Id);
            return dto;
        }).ToList();
    }

    public async Task<BrandDto?> GetByIdAsync(int id)
    {
        var b = await _uow.Repository<Brand>().Entities.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        return b?.ToDto();
    }

    public async Task<BrandDto> CreateAsync(SaveBrandDto dto)
    {
        var slug = dto.Slug.Trim();
        if (await _uow.Repository<Brand>().Entities.AnyAsync(x => x.Slug == slug))
            throw new BusinessException("Slug đã tồn tại.");

        var entity = new Brand();
        Apply(entity, dto, slug);
        await _uow.Repository<Brand>().InsertAsync(entity);
        return entity.ToDto();
    }

    public async Task<BrandDto?> UpdateAsync(int id, SaveBrandDto dto)
    {
        var entity = await _uow.Repository<Brand>().Entities.FirstOrDefaultAsync(x => x.Id == id);
        if (entity is null) return null;

        var slug = dto.Slug.Trim();
        if (await _uow.Repository<Brand>().Entities.AnyAsync(x => x.Slug == slug && x.Id != id))
            throw new BusinessException("Slug đã tồn tại.");

        Apply(entity, dto, slug);
        await _uow.SaveChangesAsync();
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _uow.Repository<Brand>().Entities.FirstOrDefaultAsync(x => x.Id == id);
        if (entity is null) return false;

        // IgnoreQueryFilters: sản phẩm đã xóa mềm vẫn giữ khóa ngoại tới thương hiệu.
        if (await _uow.Repository<Product>().Entities.IgnoreQueryFilters().AnyAsync(p => p.BrandId == id))
            throw new BusinessException("Không thể xóa thương hiệu đang có sản phẩm. Hãy chuyển sản phẩm sang thương hiệu khác hoặc tạm ẩn.");

        await _uow.Repository<Brand>().DeleteAsync(entity);
        return true;
    }

    private static void Apply(Brand e, SaveBrandDto d, string slug)
    {
        e.Name = d.Name.Trim();
        e.Slug = slug;
        e.Logo = string.IsNullOrWhiteSpace(d.Logo) ? null : d.Logo.Trim();
        e.Position = d.Position;
        e.IsActive = d.IsActive;
    }
}
