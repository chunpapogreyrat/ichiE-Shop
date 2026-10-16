using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class StaticPageService : IStaticPageService
{
    private readonly IUnitOfWork _uow;
    public StaticPageService(IUnitOfWork uow) => _uow = uow;

    private IQueryable<StaticPage> Pages => _uow.Repository<StaticPage>().Entities;

    public async Task<IReadOnlyList<StaticPageDto>> GetPublishedAsync()
    {
        var list = await Pages.AsNoTracking().Where(p => p.IsPublished)
            .OrderBy(p => p.Position).ThenBy(p => p.Id).ToListAsync();
        return list.Select(p => ToDto(p, withContent: false)).ToList();
    }

    public async Task<StaticPageDto?> GetPublishedBySlugAsync(string slug)
    {
        var s = slug.Trim().ToLowerInvariant();
        var p = await Pages.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == s && x.IsPublished);
        return p is null ? null : ToDto(p, withContent: true);
    }

    public async Task<IReadOnlyList<StaticPageDto>> GetAllAsync()
    {
        var list = await Pages.AsNoTracking().OrderBy(p => p.Position).ThenBy(p => p.Id).ToListAsync();
        return list.Select(p => ToDto(p, withContent: false)).ToList();
    }

    public async Task<StaticPageDto?> GetByIdAsync(int id)
    {
        var p = await Pages.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return p is null ? null : ToDto(p, withContent: true);
    }

    public async Task<StaticPageDto> CreateAsync(SaveStaticPageDto dto, string? actor)
    {
        var slug = dto.Slug.Trim().ToLowerInvariant();
        if (await Pages.AnyAsync(x => x.Slug == slug))
            throw new BusinessException("Đường dẫn (slug) đã được trang khác dùng.");

        var entity = new StaticPage { CreatedAt = DateTime.UtcNow };
        Apply(entity, dto, slug, actor);
        await _uow.Repository<StaticPage>().InsertAsync(entity);
        return ToDto(entity, withContent: true);
    }

    public async Task<StaticPageDto?> UpdateAsync(int id, SaveStaticPageDto dto, string? actor)
    {
        var entity = await Pages.FirstOrDefaultAsync(x => x.Id == id);
        if (entity is null) return null;

        var slug = dto.Slug.Trim().ToLowerInvariant();
        if (await Pages.AnyAsync(x => x.Slug == slug && x.Id != id))
            throw new BusinessException("Đường dẫn (slug) đã được trang khác dùng.");

        Apply(entity, dto, slug, actor);
        entity.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
        return ToDto(entity, withContent: true);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await Pages.FirstOrDefaultAsync(x => x.Id == id);
        if (entity is null) return false;
        await _uow.Repository<StaticPage>().DeleteAsync(entity);
        return true;
    }

    private static void Apply(StaticPage e, SaveStaticPageDto d, string slug, string? actor)
    {
        e.Title = d.Title.Trim();
        e.Slug = slug;
        e.Summary = string.IsNullOrWhiteSpace(d.Summary) ? null : d.Summary.Trim();
        e.Content = d.Content.Trim();
        e.ShowInFooter = d.ShowInFooter;
        e.IsPublished = d.IsPublished;
        e.Position = d.Position;
        e.UpdatedBy = string.IsNullOrWhiteSpace(actor) ? null : actor;
    }

    private static StaticPageDto ToDto(StaticPage p, bool withContent) => new()
    {
        Id = p.Id,
        Slug = p.Slug,
        Title = p.Title,
        Summary = p.Summary,
        Content = withContent ? p.Content : string.Empty,
        ShowInFooter = p.ShowInFooter,
        IsPublished = p.IsPublished,
        Position = p.Position,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
        UpdatedBy = p.UpdatedBy
    };
}
