namespace IchiEShop.Catalog.Domain;

public class Category
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Code { get; set; }
    public int? ParentId { get; set; }
    public string? Icon { get; set; }
    public string? Description { get; set; }
    public int Position { get; set; }
    public bool IsActive { get; set; }
    public Category? Parent { get; set; }
    public ICollection<Category> Children { get; set; } = new List<Category>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
