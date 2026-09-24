using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class SupplierFormVm
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Tên nhà cung cấp là bắt buộc.")]
    [StringLength(150, ErrorMessage = "Tên không quá 150 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "Nhóm hàng không quá 150 ký tự.")]
    public string? ContactGroup { get; set; }

    [StringLength(255, ErrorMessage = "Địa chỉ không quá 255 ký tự.")]
    public string? Address { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string? Email { get; set; }

    [StringLength(30, ErrorMessage = "Số điện thoại không quá 30 ký tự.")]
    public string? Phone { get; set; }

    [StringLength(100, ErrorMessage = "Quốc gia không quá 100 ký tự.")]
    public string? Country { get; set; }

    [DataType(DataType.Date)]
    public DateTime? ContractExpiry { get; set; }

    public string Status { get; set; } = "Đang nhập";
}
