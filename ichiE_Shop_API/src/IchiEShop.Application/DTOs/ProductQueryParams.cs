namespace IchiEShop.Application.DTOs;

public class ProductQueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public int? CategoryId { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; } // price_asc | price_desc | newest
}
