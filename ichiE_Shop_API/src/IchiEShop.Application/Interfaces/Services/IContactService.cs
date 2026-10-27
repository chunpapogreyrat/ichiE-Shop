using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IContactService
{
    Task<ContactRequestDto> CreateAsync(CreateContactDto dto);
    Task<PagedResult<ContactRequestDto>> GetPagedAsync(ContactQueryParams query);
    Task<ContactRequestDto?> GetByIdAsync(int id);
    Task<ContactRequestDto?> UpdateStatusAsync(int id, string status);
}
