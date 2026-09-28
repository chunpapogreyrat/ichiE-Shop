namespace IchiEShop.Application.DTOs;

/// <summary>Voucher đang dùng được — chỉ các trường khách cần biết (không lộ lượt dùng/giới hạn nội bộ).</summary>
public class AvailableCouponDto
{
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DiscountType { get; set; } = string.Empty;
    public decimal DiscountValue { get; set; }
    public decimal MinOrderAmount { get; set; }
    public DateTime? ExpiryDate { get; set; }
}
