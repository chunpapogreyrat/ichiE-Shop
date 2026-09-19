using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _uow;
    public CategoryService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync()
    {
        var list = await _uow.Repository<Category>().Entities.AsNoTracking()
            .OrderBy(c => c.Position).ThenBy(c => c.Id).ToListAsync();
        return list.Select(c => c.ToDto()).ToList();
    }

    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        var c = await _uow.Repository<Category>().Entities.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        return c?.ToDto();
    }
}
