using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class ContactService : IContactService
{
    private static readonly string[] AllowedStatuses = { "New", "Processing", "Resolved" };
    private readonly IUnitOfWork _uow;

    public ContactService(IUnitOfWork uow) => _uow = uow;

    public async Task<ContactRequestDto> CreateAsync(CreateContactDto dto)
    {
        var contact = new ContactRequest
        {
            Code = "LH-" + Random.Shared.Next(100000, 999999),
            FullName = dto.FullName,
            Email = dto.Email,
            Phone = dto.Phone,
            Subject = dto.Subject,
            Message = dto.Message,
            Status = "New",
            CreatedAt = DateTime.UtcNow
        };
        await _uow.Repository<ContactRequest>().InsertAsync(contact);
        return contact.ToDto();
    }

    public async Task<PagedResult<ContactRequestDto>> GetPagedAsync(ContactQueryParams query)
    {
        var q = _uow.Repository<ContactRequest>().Entities.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Status))
            q = q.Where(c => c.Status == query.Status);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(c => (c.Code != null && c.Code.Contains(s))
                          || c.FullName.Contains(s)
                          || (c.Email != null && c.Email.Contains(s))
                          || (c.Subject != null && c.Subject.Contains(s)));
        }
        q = q.OrderByDescending(c => c.CreatedAt);
        var total = await q.CountAsync();
        var page = query.Page < 1 ? 1 : query.Page;
        var size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;
        var entities = await q.Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<ContactRequestDto>
        {
            Items = entities.Select(e => e.ToDto()).ToList(),
            Page = page,
            PageSize = size,
            TotalItems = total
        };
    }

    public async Task<ContactRequestDto?> GetByIdAsync(int id)
    {
        var c = await _uow.Repository<ContactRequest>().Entities.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return c?.ToDto();
    }

    public async Task<ContactRequestDto?> UpdateStatusAsync(int id, string status)
    {
        var canonical = AllowedStatuses.FirstOrDefault(s => s.Equals(status, StringComparison.OrdinalIgnoreCase));
        if (canonical is null)
            throw new BusinessException("Trạng thái không hợp lệ.");

        var c = await _uow.Repository<ContactRequest>().Entities.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return null;

        c.Status = canonical;
        if (canonical == "Resolved")
        {
            if (c.ResolvedAt is null)
                c.ResolvedAt = DateTime.UtcNow;
        }
        else
        {
            c.ResolvedAt = null;
        }
        await _uow.SaveChangesAsync();
        return c.ToDto();
    }
}
