namespace IchiEShop.Catalog.Application.DTOs;

public class CategoryDto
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
    public int ProductCount { get; set; }
}
