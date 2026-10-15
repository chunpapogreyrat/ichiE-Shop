namespace IchiEShop.Application.DTOs;
public class ConsignmentItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? CategoryCode { get; set; }
    public string Condition { get; set; } = null!;
    public string? ConditionLabel { get; set; }
    public decimal? OriginalPrice { get; set; }
    public decimal? UsedPrice { get; set; }
    public string? Description { get; set; }
    public string? BaseProductSlug { get; set; }
    public string Status { get; set; } = null!;
    /// <summary>Ảnh đầu tiên khách gửi kèm (null nếu không có) — thẻ Chợ 2nd hiện ảnh thật thay vì ảnh trống.</summary>
    public string? ImageUrl { get; set; }
}
