namespace IchiEShop.Catalog.Application.DTOs;

public class ProductDto
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public int? BrandId { get; set; }
    public int? SeriesId { get; set; }
    public int? SupplierId { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string SKU { get; set; } = null!;
    public string? ShortDescription { get; set; }
    public string? Grade { get; set; }
    public string? Scale { get; set; }
    public decimal Price { get; set; }
    public decimal? SalePrice { get; set; }
    public decimal? OldPrice { get; set; }
    public int? DiscountPercent { get; set; }
    public int StockQuantity { get; set; }
    public string ProductStatus { get; set; } = null!;
    public bool IsFeatured { get; set; }
    public bool IsPreOrder { get; set; }
    public decimal Rating { get; set; }
    public int ReviewCount { get; set; }
    public int SoldCount { get; set; }
    public string? PrimaryImageUrl { get; set; }
}
