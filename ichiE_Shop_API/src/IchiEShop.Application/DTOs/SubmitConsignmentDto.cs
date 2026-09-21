namespace IchiEShop.Application.DTOs;
public class SubmitConsignmentDto
{
    public string Name { get; set; } = null!;
    public string? CategoryCode { get; set; }
    public string Condition { get; set; } = null!;
    public string? ConditionLabel { get; set; }
    public decimal? OriginalPrice { get; set; }
    public string? SellerName { get; set; }
    public string? SellerContact { get; set; }
    public string? Description { get; set; }
    public string? BaseProductSlug { get; set; }
}
