using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Catalog.Application.DTOs;

public class CreateProductDto
{
    [Required, StringLength(200)]
    public string Name { get; set; } = null!;

    [Required, StringLength(200)]
    public string Slug { get; set; } = null!;

    [Required, StringLength(100)]
    public string SKU { get; set; } = null!;

    [Required]
    public int CategoryId { get; set; }

    public int? BrandId { get; set; }
    public int? SeriesId { get; set; }
    public int? SupplierId { get; set; }

    public string? ShortDescription { get; set; }
    public string? Description { get; set; }

    [StringLength(50)]
    public string? Grade { get; set; }

    [StringLength(50)]
    public string? Scale { get; set; }

    public string? Material { get; set; }

    [Range(0, 999999999)]
    public decimal Price { get; set; }

    [Range(0, 999999999)]
    public decimal? SalePrice { get; set; }

    public decimal? OldPrice { get; set; }

    [Range(0, 100)]
    public int? DiscountPercent { get; set; }

    [Range(0, 1000000)]
    public int StockQuantity { get; set; }

    public string? ProductStatus { get; set; } = "Available";

    public bool IsFeatured { get; set; }

    public bool IsPreOrder { get; set; }
}
