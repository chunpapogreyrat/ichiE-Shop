namespace IchiEShop.Application.DTOs;

public class ProductDetailDto : ProductDto
{
    public string? Description { get; set; }
    public string? Material { get; set; }
    public List<string> Images { get; set; } = new();
}
