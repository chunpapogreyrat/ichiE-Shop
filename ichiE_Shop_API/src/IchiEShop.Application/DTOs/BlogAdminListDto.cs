namespace IchiEShop.Application.DTOs;

public class BlogAdminListDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string CategoryTitle { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? SubmitterName { get; set; }
    public string? AuthorName { get; set; }
    public int ViewCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
