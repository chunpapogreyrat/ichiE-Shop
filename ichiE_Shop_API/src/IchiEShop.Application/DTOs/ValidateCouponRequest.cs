namespace IchiEShop.Application.DTOs;

public class ValidateCouponRequest
{
    public string Code { get; set; } = null!;
    public decimal Subtotal { get; set; }
}
