using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;

namespace IchiEShop.Services.Mappings;

public static class ReviewMappings
{
    public static ReviewDto ToDto(this Review r) => new()
    {
        Id = r.Id,
        ProductId = r.ProductId,
        AuthorName = r.AuthorName,
        Rating = r.Rating,
        Content = r.Content,
        Status = r.Status,
        CreatedAt = r.CreatedAt
    };
}
