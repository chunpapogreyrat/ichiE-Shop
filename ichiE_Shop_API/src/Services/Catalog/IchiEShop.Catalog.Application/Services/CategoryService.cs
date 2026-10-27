using IchiEShop.Catalog.Application.Common;
using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Application.Interfaces;
using IchiEShop.Catalog.Domain;
using IchiEShop.Catalog.Application.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Catalog.Application.Services;

/// <summary>Danh mục sản phẩm (Catalog service). Tạo / sửa / xóa phát <c>CategoryCatalogChanged</c> — Core giữ bản sao cho dashboard.</summary>
public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _uow;
    private readonly IIntegrationEvents _events;

    public CategoryService(IUnitOfWork uow, IIntegrationEvents events)
    {
        _uow = uow;
        _events = events;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync()
    {
        var list = await _uow.Repository<Category>().Entities.AsNoTracking()
            .OrderBy(c => c.Position).ThenBy(c => c.Id).ToListAsync();

        var counts = await _uow.Repository<Product>().Entities.AsNoTracking()
            .GroupBy(p => p.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        return list.Select(c =>
        {
            var dto = c.ToDto();
            dto.ProductCount = counts.GetValueOrDefault(c.Id);
            return dto;
        }).ToList();
    }

    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        var c = await _uow.Repository<Category>().Entities.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        return c?.ToDto();
    }

    public async Task<CategoryDto> CreateAsync(SaveCategoryDto dto)
    {
        var slug = dto.Slug.Trim();
        if (await _uow.Repository<Category>().Entities.AnyAsync(c => c.Slug == slug))
            throw new BusinessException("Slug đã tồn tại.");

        var entity = new Category();
        Apply(entity, dto, slug);
        await _uow.BeginTransactionAsync();
        try
        {
            await _uow.Repository<Category>().InsertAsync(entity);   // cần Id cho sự kiện
            await _events.PublishAsync(CatalogEvents.From(entity));
            await _uow.CommitTransactionAsync();
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            throw;
        }
        return entity.ToDto();
    }

    public async Task<CategoryDto?> UpdateAsync(int id, SaveCategoryDto dto)
    {
        var entity = await _uow.Repository<Category>().Entities.FirstOrDefaultAsync(c => c.Id == id);
        if (entity is null) return null;

        var slug = dto.Slug.Trim();
        if (await _uow.Repository<Category>().Entities.AnyAsync(c => c.Slug == slug && c.Id != id))
            throw new BusinessException("Slug đã tồn tại.");

        Apply(entity, dto, slug);
        await _events.PublishAsync(CatalogEvents.From(entity));
        await _uow.SaveChangesAsync();
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _uow.Repository<Category>().Entities.FirstOrDefaultAsync(c => c.Id == id);
        if (entity is null) return false;

        // IgnoreQueryFilters: sản phẩm đã xóa mềm vẫn giữ khóa ngoại tới danh mục.
        if (await _uow.Repository<Product>().Entities.IgnoreQueryFilters().AnyAsync(p => p.CategoryId == id))
            throw new BusinessException("Không thể xóa danh mục đang có sản phẩm. Hãy chuyển sản phẩm sang danh mục khác hoặc tạm ẩn danh mục.");
        if (await _uow.Repository<Category>().Entities.AnyAsync(c => c.ParentId == id))
            throw new BusinessException("Không thể xóa danh mục đang có danh mục con.");

        await _events.PublishAsync(CatalogEvents.From(entity, deleted: true));
        await _uow.Repository<Category>().DeleteAsync(entity);
        return true;
    }

    private static void Apply(Category e, SaveCategoryDto d, string slug)
    {
        e.Title = d.Title.Trim();
        e.Slug = slug;
        e.Code = string.IsNullOrWhiteSpace(d.Code) ? null : d.Code.Trim();
        e.Icon = string.IsNullOrWhiteSpace(d.Icon) ? null : d.Icon.Trim();
        e.Description = string.IsNullOrWhiteSpace(d.Description) ? null : d.Description.Trim();
        e.Position = d.Position;
        e.IsActive = d.IsActive;
    }
}
