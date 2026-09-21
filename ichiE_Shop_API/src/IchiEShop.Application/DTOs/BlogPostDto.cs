namespace IchiEShop.Application.DTOs;

public class BlogPostDto
{
    public int Id { get; set; }
    public int BlogCategoryId { get; set; }
    public string Title { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Excerpt { get; set; }
    public string? Thumbnail { get; set; }
    public string? AuthorName { get; set; }
    public string Source { get; set; } = null!;
    public bool IsFeatured { get; set; }
    public int ReadMinutes { get; set; }
    public int ViewCount { get; set; }
    public DateTime? PublishedAt { get; set; }
}
