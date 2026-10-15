using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;

namespace IchiEShop.Services.Mappings;

public static class CommunityMappings
{
    public static BlogCategoryDto ToDto(this BlogCategory c) => new()
    { Id = c.Id, Title = c.Title, Slug = c.Slug, Code = c.Code };

    public static BlogPostDto ToCardDto(this BlogPost p) => new()
    { Id = p.Id, BlogCategoryId = p.BlogCategoryId, Title = p.Title, Slug = p.Slug, Excerpt = p.Excerpt,
      Thumbnail = p.Thumbnail, AuthorName = p.AuthorName, Source = p.Source, IsFeatured = p.IsFeatured,
      ReadMinutes = p.ReadMinutes, ViewCount = p.ViewCount, PublishedAt = p.PublishedAt };

    public static BlogPostDetailDto ToDetailDto(this BlogPost p) => new()
    { Id = p.Id, BlogCategoryId = p.BlogCategoryId, Title = p.Title, Slug = p.Slug, Excerpt = p.Excerpt,
      Thumbnail = p.Thumbnail, AuthorName = p.AuthorName, Source = p.Source, IsFeatured = p.IsFeatured,
      ReadMinutes = p.ReadMinutes, ViewCount = p.ViewCount, PublishedAt = p.PublishedAt, Content = p.Content };

    public static BlogAdminListDto ToAdminListDto(this BlogPost p) => new()
    {
        Id = p.Id,
        Title = p.Title,
        Slug = p.Slug,
        CategoryTitle = p.Category?.Title ?? string.Empty,
        Source = p.Source,
        Status = p.Status,
        SubmitterName = p.SubmitterName,
        AuthorName = p.AuthorName,
        ViewCount = p.ViewCount,
        CreatedAt = p.CreatedAt
    };

    public static BlogAdminDetailDto ToAdminDetailDto(this BlogPost p) => new()
    {
        Id = p.Id,
        Title = p.Title,
        Slug = p.Slug,
        CategoryTitle = p.Category?.Title ?? string.Empty,
        Source = p.Source,
        Status = p.Status,
        AuthorName = p.AuthorName,
        SubmitterName = p.SubmitterName,
        SubmitterContact = p.SubmitterContact,
        Excerpt = p.Excerpt,
        Content = p.Content,
        Thumbnail = p.Thumbnail,
        ReadMinutes = p.ReadMinutes,
        ViewCount = p.ViewCount,
        CreatedAt = p.CreatedAt,
        PublishedAt = p.PublishedAt,
        Images = p.Images.OrderBy(i => i.Position).Select(i => i.ImageUrl).ToList()
    };

    public static ConsignmentItemDto ToDto(this ConsignmentItem c) => new()
    { Id = c.Id, Name = c.Name, CategoryCode = c.CategoryCode, Condition = c.Condition,
      ConditionLabel = c.ConditionLabel, OriginalPrice = c.OriginalPrice, UsedPrice = c.UsedPrice,
      Description = c.Description, BaseProductSlug = c.BaseProductSlug, Status = c.Status,
      ImageUrl = c.Images.OrderBy(i => i.Position).Select(i => i.ImageUrl).FirstOrDefault() };

    public static ConsignmentAdminDto ToAdminDto(this ConsignmentItem c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        CategoryCode = c.CategoryCode,
        Condition = c.Condition,
        ConditionLabel = c.ConditionLabel,
        OriginalPrice = c.OriginalPrice,
        UsedPrice = c.UsedPrice,
        SellerName = c.SellerName,
        SellerContact = c.SellerContact,
        Description = c.Description,
        BaseProductSlug = c.BaseProductSlug,
        Status = c.Status,
        CreatedAt = c.CreatedAt,
        Images = c.Images.OrderBy(i => i.Position).Select(i => i.ImageUrl).ToList()
    };

    public static ContactRequestDto ToDto(this ContactRequest c) => new()
    { Id = c.Id, Code = c.Code, FullName = c.FullName, Email = c.Email, Phone = c.Phone,
      Subject = c.Subject, Message = c.Message, Status = c.Status, CreatedAt = c.CreatedAt,
      ResolvedAt = c.ResolvedAt };
}
