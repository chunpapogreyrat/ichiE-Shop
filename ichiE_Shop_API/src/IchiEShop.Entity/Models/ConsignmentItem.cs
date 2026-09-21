using IchiEShop.Entity.Common;

namespace IchiEShop.Entity.Models;

public class ConsignmentItem : AuditableEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? CategoryCode { get; set; }
    public string Condition { get; set; } = null!;
    public string? ConditionLabel { get; set; }
    public decimal? OriginalPrice { get; set; }
    public decimal? UsedPrice { get; set; }
    public string? SellerName { get; set; }
    public string? SellerContact { get; set; }
    public string? Description { get; set; }
    public string? BaseProductSlug { get; set; }
    public string Status { get; set; } = "PendingPricing";
    public ICollection<ConsignmentImage> Images { get; set; } = new List<ConsignmentImage>();
}
