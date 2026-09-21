using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class CouponFormVm
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Mã coupon là bắt buộc.")]
    [StringLength(50, ErrorMessage = "Mã coupon không quá 50 ký tự.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "Mô tả không quá 255 ký tự.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Loại giảm giá là bắt buộc.")]
    public string DiscountType { get; set; } = "Amount";

    [Range(0.01, 1000000000, ErrorMessage = "Giá trị giảm phải từ 0.01 đến 1,000,000,000.")]
    public decimal DiscountValue { get; set; }

    [Range(0, 1000000000, ErrorMessage = "Đơn tối thiểu phải từ 0 đến 1,000,000,000.")]
    public decimal MinOrderAmount { get; set; }

    [Range(0, 1000000, ErrorMessage = "Lượt sử dụng phải từ 0 đến 1,000,000.")]
    public int? UsageLimit { get; set; }

    [DataType(DataType.Date)]
    public DateTime? ExpiryDate { get; set; }

    public string Status { get; set; } = "Active";

    public int UsedCount { get; set; }
}
