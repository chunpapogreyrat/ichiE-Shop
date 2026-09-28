using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class AddressDto
{
    public int Id { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? Ward { get; set; }
    public string AddressLine { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

public class SaveAddressDto
{
    [Required(ErrorMessage = "Tên người nhận là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Tên người nhận không quá 100 ký tự.")]
    public string RecipientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Số điện thoại là bắt buộc.")]
    [RegularExpression(@"^[0-9+\s().-]{8,20}$", ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string Phone { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Tỉnh/Thành không quá 100 ký tự.")]
    public string? Province { get; set; }

    [StringLength(100, ErrorMessage = "Quận/Huyện không quá 100 ký tự.")]
    public string? District { get; set; }

    [StringLength(100, ErrorMessage = "Phường/Xã không quá 100 ký tự.")]
    public string? Ward { get; set; }

    [Required(ErrorMessage = "Địa chỉ cụ thể là bắt buộc.")]
    [StringLength(255, ErrorMessage = "Địa chỉ không quá 255 ký tự.")]
    public string AddressLine { get; set; } = string.Empty;

    public bool IsDefault { get; set; }
}
