namespace IchiEShop.Catalog.Application.DTOs;

public class ProductQueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public int? CategoryId { get; set; }
    public int? BrandId { get; set; }
    public int? SeriesId { get; set; }
    public string? Status { get; set; }   // Available | Sale | New | PreOrder (khớp ProductStatus)
    public string? Grade { get; set; }    // so khớp không phân biệt hoa/thường
    public string? Scale { get; set; }    // so khớp không phân biệt hoa/thường
    public decimal? MinPrice { get; set; } // so với giá hiệu lực (SalePrice nếu có, không thì Price)
    public decimal? MaxPrice { get; set; }
    public decimal? MinRating { get; set; } // "từ N sao trở lên"
    public string? Search { get; set; }
    public string? Sort { get; set; } // price_asc | price_desc | rating | bestseller | newest
}
