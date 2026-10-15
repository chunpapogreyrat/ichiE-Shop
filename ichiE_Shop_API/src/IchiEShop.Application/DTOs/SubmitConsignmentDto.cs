using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class SubmitConsignmentDto
{
    [Required(ErrorMessage = "Tên món đồ là bắt buộc.")]
    [StringLength(220, ErrorMessage = "Tên món đồ không quá 220 ký tự.")]
    public string Name { get; set; } = null!;
    [StringLength(30, ErrorMessage = "Mã danh mục không quá 30 ký tự.")]
    public string? CategoryCode { get; set; }
    [Required(ErrorMessage = "Tình trạng là bắt buộc.")]
    [StringLength(20, ErrorMessage = "Tình trạng không quá 20 ký tự.")]
    public string Condition { get; set; } = null!;
    [StringLength(50, ErrorMessage = "Nhãn tình trạng không quá 50 ký tự.")]
    public string? ConditionLabel { get; set; }
    [Range(0, 1_000_000_000, ErrorMessage = "Giá gốc không hợp lệ.")]
    public decimal? OriginalPrice { get; set; }
    [StringLength(100, ErrorMessage = "Tên người ký gửi không quá 100 ký tự.")]
    public string? SellerName { get; set; }
    [StringLength(150, ErrorMessage = "Thông tin liên hệ không quá 150 ký tự.")]
    public string? SellerContact { get; set; }
    [StringLength(1000, ErrorMessage = "Mô tả không quá 1000 ký tự.")]
    public string? Description { get; set; }
    [StringLength(250, ErrorMessage = "Sản phẩm gốc không quá 250 ký tự.")]
    public string? BaseProductSlug { get; set; }
}
