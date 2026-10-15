namespace IchiEShop.Application.DTOs;

public class ConsignmentAdminDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? CategoryCode { get; set; }
    public string Condition { get; set; } = string.Empty;
    public string? ConditionLabel { get; set; }
    public decimal? OriginalPrice { get; set; }
    public decimal? UsedPrice { get; set; }
    public string? SellerName { get; set; }
    public string? SellerContact { get; set; }
    public string? Description { get; set; }
    public string? BaseProductSlug { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    /// <summary>Ảnh khách gửi kèm khi ký gửi, theo thứ tự Position (R15).</summary>
    public List<string> Images { get; set; } = new();
}
