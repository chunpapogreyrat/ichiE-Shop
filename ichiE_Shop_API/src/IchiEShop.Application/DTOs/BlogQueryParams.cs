namespace IchiEShop.Application.DTOs;

public class BlogQueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Status { get; set; }
    public string? Source { get; set; }
    public string? Search { get; set; }
}
