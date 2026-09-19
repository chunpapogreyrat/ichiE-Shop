using IchiEShop.Entity.Common;

namespace IchiEShop.Entity.Models;

public class BlogPost : AuditableEntity
{
    public int Id { get; set; }
    public int BlogCategoryId { get; set; }
    public string Title { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Excerpt { get; set; }
    public string? Content { get; set; }
    public string? Thumbnail { get; set; }
    public string? AuthorName { get; set; }
    public string Source { get; set; } = "Team";
    public string Status { get; set; } = "Draft";
    public bool IsFeatured { get; set; }
    public int ReadMinutes { get; set; }
    public int ViewCount { get; set; }
    public string? SubmitterName { get; set; }
    public string? SubmitterContact { get; set; }
    public DateTime? PublishedAt { get; set; }
    public BlogCategory Category { get; set; } = null!;
    public ICollection<BlogPostImage> Images { get; set; } = new List<BlogPostImage>();
}
