namespace IchiEShop.Entity.Models;

public class BlogCategory
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Code { get; set; }
    public ICollection<BlogPost> Posts { get; set; } = new List<BlogPost>();
}
