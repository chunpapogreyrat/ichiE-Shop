using IchiEShop.Inventory.Application.DTOs;
using IchiEShop.Inventory.Application.Interfaces;
using IchiEShop.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Inventory.Application.Services;

/// <summary>Nhà cung cấp / nhà phân phối (phiếu nhập kho ghi nhà cung cấp) — từ microservice G3 thuộc Inventory service.</summary>
public class SupplierService
{
    // Khớp dữ liệu seed + thiết kế admin (trạng thái quan hệ với nhà cung cấp).
    public static readonly string[] AllowedStatuses = { "Đối tác chính", "Đang nhập", "Pre-order", "Tạm dừng" };

    private readonly IInventoryDbContext _db;
    public SupplierService(IInventoryDbContext db) => _db = db;

    private static string NormalizeStatus(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return AllowedStatuses[1];
        return AllowedStatuses.FirstOrDefault(x => x.Equals(s.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new BusinessException("Trạng thái nhà cung cấp không hợp lệ.");
    }

    public async Task<IReadOnlyList<SupplierDto>> GetAllAsync() =>
        (await _db.Suppliers.AsNoTracking().OrderBy(s => s.Name).ToListAsync()).Select(ToDto).ToList();

    public async Task<SupplierDto?> GetByIdAsync(int id)
    {
        var s = await _db.Suppliers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return s is null ? null : ToDto(s);
    }

    public async Task<SupplierDto> CreateAsync(SaveSupplierDto dto)
    {
        var status = NormalizeStatus(dto.Status);
        var name = dto.Name.Trim();
        if (await _db.Suppliers.AnyAsync(s => s.Name == name))
            throw new BusinessException("Nhà cung cấp đã tồn tại.");
        var entity = new Supplier();
        Apply(entity, dto, name, status);
        _db.Suppliers.Add(entity);
        await _db.SaveChangesAsync();
        return ToDto(entity);
    }

    public async Task<SupplierDto?> UpdateAsync(int id, SaveSupplierDto dto)
    {
        var status = NormalizeStatus(dto.Status);
        var entity = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == id);
        if (entity is null) return null;
        var name = dto.Name.Trim();
        if (await _db.Suppliers.AnyAsync(s => s.Name == name && s.Id != id))
            throw new BusinessException("Nhà cung cấp đã tồn tại.");
        Apply(entity, dto, name, status);
        await _db.SaveChangesAsync();
        return ToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == id);
        if (entity is null) return false;
        // Inventory biết nhà cung cấp của từng sản phẩm qua sự kiện danh mục.
        if (await _db.Products.AnyAsync(p => p.SupplierId == id))
            throw new BusinessException("Không thể xóa nhà cung cấp đang gắn với sản phẩm. Hãy đổi trạng thái sang Tạm dừng.");
        _db.Suppliers.Remove(entity);
        await _db.SaveChangesAsync();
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

    private static SupplierDto ToDto(Supplier s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        ContactGroup = s.ContactGroup,
        Address = s.Address,
        Email = s.Email,
        Phone = s.Phone,
        Country = s.Country,
        ContractExpiry = s.ContractExpiry,
        Status = s.Status
    };
}
