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
        return list.Select(b => b.ToDto()).ToList();
    }

    public async Task<BrandDto?> GetByIdAsync(int id)
    {
        var b = await _uow.Repository<Brand>().Entities.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        return b?.ToDto();
    }
}
