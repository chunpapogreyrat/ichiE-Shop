using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Sổ địa chỉ của khách. Mọi thao tác đều theo <c>userId</c> (từ token) — không bao giờ đụng địa chỉ người khác.</summary>
public interface IAddressService
{
    Task<IReadOnlyList<AddressDto>> GetByUserAsync(string userId);
    Task<AddressDto> CreateAsync(string userId, SaveAddressDto dto);
    /// <returns>null nếu địa chỉ không tồn tại hoặc không thuộc userId.</returns>
    Task<AddressDto?> UpdateAsync(string userId, int id, SaveAddressDto dto);
    Task<bool> DeleteAsync(string userId, int id);
    Task<AddressDto?> SetDefaultAsync(string userId, int id);
}
