using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class AddressService : IAddressService
{
    public const int MaxAddressesPerUser = 10;

    private readonly IUnitOfWork _uow;
    public AddressService(IUnitOfWork uow) => _uow = uow;

    private IQueryable<Address> Mine(string userId) => _uow.Repository<Address>().Entities.Where(a => a.UserId == userId);

    public async Task<IReadOnlyList<AddressDto>> GetByUserAsync(string userId)
    {
        var list = await Mine(userId).AsNoTracking()
            .OrderByDescending(a => a.IsDefault).ThenByDescending(a => a.Id).ToListAsync();
        return list.Select(ToDto).ToList();
    }

    public async Task<AddressDto> CreateAsync(string userId, SaveAddressDto dto)
    {
        var existing = await Mine(userId).ToListAsync();
        if (existing.Count >= MaxAddressesPerUser)
            throw new BusinessException($"Sổ địa chỉ tối đa {MaxAddressesPerUser} địa chỉ. Hãy xóa bớt địa chỉ cũ.");

        // Địa chỉ đầu tiên luôn là mặc định.
        var makeDefault = dto.IsDefault || existing.Count == 0;
        if (makeDefault) foreach (var a in existing) a.IsDefault = false;

        var entity = new Address { UserId = userId, IsDefault = makeDefault };
        Apply(entity, dto);
        await _uow.Repository<Address>().InsertAsync(entity);   // lưu luôn cả thay đổi cờ mặc định của các địa chỉ cũ
        return ToDto(entity);
    }

    public async Task<AddressDto?> UpdateAsync(string userId, int id, SaveAddressDto dto)
    {
        var all = await Mine(userId).ToListAsync();
        var entity = all.FirstOrDefault(a => a.Id == id);
        if (entity is null) return null;

        Apply(entity, dto);
        // Chỉ bật mặc định ở đây; muốn bỏ mặc định thì đặt địa chỉ khác làm mặc định (luôn có đúng 1 mặc định).
        if (dto.IsDefault && !entity.IsDefault)
        {
            foreach (var a in all) a.IsDefault = false;
            entity.IsDefault = true;
        }

        await _uow.SaveChangesAsync();
        return ToDto(entity);
    }

    public async Task<bool> DeleteAsync(string userId, int id)
    {
        var all = await Mine(userId).ToListAsync();
        var entity = all.FirstOrDefault(a => a.Id == id);
        if (entity is null) return false;

        var wasDefault = entity.IsDefault;
        await _uow.Repository<Address>().DeleteAsync(entity, saveChanges: false);

        if (wasDefault)
        {
            // Xóa địa chỉ mặc định → chuyển mặc định sang địa chỉ mới nhất còn lại.
            var next = all.Where(a => a.Id != id).OrderByDescending(a => a.Id).FirstOrDefault();
            if (next is not null) next.IsDefault = true;
        }

        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<AddressDto?> SetDefaultAsync(string userId, int id)
    {
        var all = await Mine(userId).ToListAsync();
        var entity = all.FirstOrDefault(a => a.Id == id);
        if (entity is null) return null;

        foreach (var a in all) a.IsDefault = a.Id == id;
        await _uow.SaveChangesAsync();
        return ToDto(entity);
    }

    private static void Apply(Address e, SaveAddressDto d)
    {
        e.RecipientName = d.RecipientName.Trim();
        e.Phone = d.Phone.Trim();
        e.Province = Clean(d.Province);
        e.District = Clean(d.District);
        e.Ward = Clean(d.Ward);
        e.AddressLine = d.AddressLine.Trim();
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static AddressDto ToDto(Address a) => new()
    {
        Id = a.Id,
        RecipientName = a.RecipientName,
        Phone = a.Phone,
        Province = a.Province,
        District = a.District,
        Ward = a.Ward,
        AddressLine = a.AddressLine,
        IsDefault = a.IsDefault
    };
}
