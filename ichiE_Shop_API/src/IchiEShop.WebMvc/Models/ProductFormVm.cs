using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class ProductFormVm
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Tên sản phẩm là bắt buộc.")]
    [StringLength(200, ErrorMessage = "Tên sản phẩm không quá 200 ký tự.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Slug là bắt buộc.")]
    [StringLength(200, ErrorMessage = "Slug không quá 200 ký tự.")]
    public string Slug { get; set; } = null!;

    [Required(ErrorMessage = "Mã SKU là bắt buộc.")]
    [StringLength(100, ErrorMessage = "SKU không quá 100 ký tự.")]
    public string SKU { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    public int CategoryId { get; set; }

    public int? BrandId { get; set; }

    public int? SeriesId { get; set; }

    public int? SupplierId { get; set; }

    public string? ShortDescription { get; set; }

    public string? Description { get; set; }

    [StringLength(50, ErrorMessage = "Phân cấp (Grade) không quá 50 ký tự.")]
    public string? Grade { get; set; }

    [StringLength(50, ErrorMessage = "Tỉ lệ (Scale) không quá 50 ký tự.")]
    public string? Scale { get; set; }

    public string? Material { get; set; }

    [Range(0, 999999999, ErrorMessage = "Giá phải từ 0 đến 999,999,999 ₫.")]
    public decimal Price { get; set; }

    [Range(0, 999999999, ErrorMessage = "Giá khuyến mãi phải từ 0 đến 999,999,999 ₫.")]
    public decimal? SalePrice { get; set; }

    public decimal? OldPrice { get; set; }

    [Range(0, 100, ErrorMessage = "Phần trăm giảm giá phải từ 0 đến 100%.")]
    public int? DiscountPercent { get; set; }

    [Range(0, 1000000, ErrorMessage = "Số lượng kho phải từ 0 đến 1,000,000.")]
    public int StockQuantity { get; set; }

    public string ProductStatus { get; set; } = "Available";

    public bool IsFeatured { get; set; }

    public bool IsPreOrder { get; set; }

    public string? PrimaryImageUrl { get; set; }
}
