using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class AddressFormVm
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Nhập tên người nhận.")]
    [StringLength(100, ErrorMessage = "Tên người nhận không quá 100 ký tự.")]
    public string RecipientName { get; set; } = "";

    [Required(ErrorMessage = "Nhập số điện thoại.")]
    [RegularExpression(@"^[0-9+\s().-]{8,20}$", ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string Phone { get; set; } = "";

    [StringLength(100, ErrorMessage = "Tỉnh/Thành không quá 100 ký tự.")]
    public string? Province { get; set; }

    [StringLength(100, ErrorMessage = "Quận/Huyện không quá 100 ký tự.")]
    public string? District { get; set; }

    [StringLength(100, ErrorMessage = "Phường/Xã không quá 100 ký tự.")]
    public string? Ward { get; set; }

    [Required(ErrorMessage = "Nhập địa chỉ cụ thể.")]
    [StringLength(255, ErrorMessage = "Địa chỉ không quá 255 ký tự.")]
    public string AddressLine { get; set; } = "";

    public bool IsDefault { get; set; }
}
