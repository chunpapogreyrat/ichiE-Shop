using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class SupplierService : ISupplierService
{
    // Khớp dữ liệu seed + thiết kế admin (trạng thái quan hệ với nhà cung cấp).
    public static readonly string[] AllowedStatuses = { "Đối tác chính", "Đang nhập", "Pre-order", "Tạm dừng" };

    private readonly IUnitOfWork _uow;
    public SupplierService(IUnitOfWork uow) => _uow = uow;

    private static string NormalizeStatus(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return AllowedStatuses[1];
        return AllowedStatuses.FirstOrDefault(x => x.Equals(s.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new BusinessException("Trạng thái nhà cung cấp không hợp lệ.");
    }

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

    public async Task<SupplierDto> CreateAsync(SaveSupplierDto dto)
    {
        var status = NormalizeStatus(dto.Status);
        var name = dto.Name.Trim();
        if (await _uow.Repository<Supplier>().Entities.AnyAsync(s => s.Name == name))
            throw new BusinessException("Nhà cung cấp đã tồn tại.");

        var entity = new Supplier();
        Apply(entity, dto, name, status);
        await _uow.Repository<Supplier>().InsertAsync(entity);
        return entity.ToDto();
    }

    public async Task<SupplierDto?> UpdateAsync(int id, SaveSupplierDto dto)
    {
        var status = NormalizeStatus(dto.Status);
        var entity = await _uow.Repository<Supplier>().Entities.FirstOrDefaultAsync(s => s.Id == id);
        if (entity is null) return null;

        var name = dto.Name.Trim();
        if (await _uow.Repository<Supplier>().Entities.AnyAsync(s => s.Name == name && s.Id != id))
            throw new BusinessException("Nhà cung cấp đã tồn tại.");

        Apply(entity, dto, name, status);
        await _uow.SaveChangesAsync();
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _uow.Repository<Supplier>().Entities.FirstOrDefaultAsync(s => s.Id == id);
        if (entity is null) return false;

        if (await _uow.Repository<Product>().Entities.IgnoreQueryFilters().AnyAsync(p => p.SupplierId == id))
            throw new BusinessException("Không thể xóa nhà cung cấp đang gắn với sản phẩm. Hãy đổi trạng thái sang Tạm dừng.");

        await _uow.Repository<Supplier>().DeleteAsync(entity);
        return true;
    }

    private static void Apply(Supplier e, SaveSupplierDto d, string name, string status)
    {
        e.Name = name;
        e.ContactGroup = Clean(d.ContactGroup);
        e.Address = Clean(d.Address);
        e.Email = Clean(d.Email);
        e.Phone = Clean(d.Phone);
        e.Country = Clean(d.Country);
        e.ContractExpiry = d.ContractExpiry;
        e.Status = status;
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
