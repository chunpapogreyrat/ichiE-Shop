using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;

namespace IchiEShop.Services.Mappings;

public static class LookupMappings
{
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
