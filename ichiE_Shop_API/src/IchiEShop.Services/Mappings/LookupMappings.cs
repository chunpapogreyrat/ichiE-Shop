using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;

namespace IchiEShop.Services.Mappings;

public static class LookupMappings
{
    public static CategoryDto ToDto(this Category c) => new()
    {
        Id = c.Id,
        Title = c.Title,
        Slug = c.Slug,
        Code = c.Code,
        ParentId = c.ParentId,
        Icon = c.Icon,
        Description = c.Description,
        Position = c.Position,
        IsActive = c.IsActive
    };

    public static BrandDto ToDto(this Brand b) => new()
    {
        Id = b.Id,
        Name = b.Name,
        Slug = b.Slug,
        Logo = b.Logo,
        Position = b.Position,
        IsActive = b.IsActive
    };

    public static SeriesDto ToDto(this Series s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        Slug = s.Slug,
        Icon = s.Icon,
        IsActive = s.IsActive
    };

    public static SupplierDto ToDto(this Supplier s) => new()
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

    public static BannerDto ToDto(this Banner b) => new()
    {
        Id = b.Id,
        ImageUrl = b.ImageUrl,
        Alt = b.Alt,
        LinkUrl = b.LinkUrl,
        Position = b.Position,
        IsActive = b.IsActive
    };
}
