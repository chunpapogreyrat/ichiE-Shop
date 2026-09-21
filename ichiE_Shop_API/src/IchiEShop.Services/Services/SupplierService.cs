using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class SupplierService : ISupplierService
{
    private readonly IUnitOfWork _uow;
    public SupplierService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<SupplierDto>> GetAllAsync()
    {
        var list = await _uow.Repository<Supplier>().Entities.AsNoTracking()
            .OrderBy(s => s.Name).ToListAsync();
        return list.Select(s => s.ToDto()).ToList();
    }

    public async Task<SupplierDto?> GetByIdAsync(int id)
    {
        var s = await _uow.Repository<Supplier>().Entities.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        return s?.ToDto();
    }
}
