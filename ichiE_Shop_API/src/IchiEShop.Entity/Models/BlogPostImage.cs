namespace IchiEShop.Entity.Models;

public class BlogPostImage
{
    public int Id { get; set; }
    public int BlogPostId { get; set; }
    public string ImageUrl { get; set; } = null!;
    public int Position { get; set; }
    public BlogPost Post { get; set; } = null!;
}
