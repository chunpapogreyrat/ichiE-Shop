using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Models;

public class BlogPostVm
{
    public BlogPostDetailDto Post { get; set; } = null!;
    public BlogCategoryDto? Category { get; set; }
    public Dictionary<int, BlogCategoryDto> CategoryLookup { get; set; } = new();
    public List<BlogPostDto> Latest { get; set; } = new();
    public List<BlogPostDto> Related { get; set; } = new();
    public Dictionary<int, int> TopicCounts { get; set; } = new();
}
