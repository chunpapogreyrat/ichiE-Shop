namespace IchiEShop.Application.DTOs;

public class CouponValidationResult
{
    public bool Valid { get; set; }
    public string Message { get; set; } = null!;
    public string? Code { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
}
