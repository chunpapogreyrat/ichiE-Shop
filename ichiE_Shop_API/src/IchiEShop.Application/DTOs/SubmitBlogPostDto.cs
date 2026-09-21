namespace IchiEShop.Application.DTOs;
public class SubmitBlogPostDto
{
    public int BlogCategoryId { get; set; }
    public string Title { get; set; } = null!;
    public string? Excerpt { get; set; }
    public string? Content { get; set; }
    public string? Thumbnail { get; set; }
    public string? SubmitterName { get; set; }
    public string? SubmitterContact { get; set; }
}
