namespace IchiEShop.Application.DTOs;

public class BlogCategoryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Code { get; set; }
}
