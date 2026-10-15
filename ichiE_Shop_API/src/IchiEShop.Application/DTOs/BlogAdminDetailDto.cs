namespace IchiEShop.Application.DTOs;

public class BlogAdminDetailDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string CategoryTitle { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? AuthorName { get; set; }
    public string? SubmitterName { get; set; }
    public string? SubmitterContact { get; set; }
    public string? Excerpt { get; set; }
    public string? Content { get; set; }
    public string? Thumbnail { get; set; }
    public int ReadMinutes { get; set; }
    public int ViewCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    /// <summary>Ảnh khách gửi kèm bài viết, theo thứ tự Position (R15).</summary>
    public List<string> Images { get; set; } = new();
}
