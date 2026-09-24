using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

/// <summary>Form tạo/sửa tài khoản. Khi sửa: Email chỉ đọc, không có mật khẩu.</summary>
public class UserFormVm
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string? Email { get; set; }

    [StringLength(30, ErrorMessage = "Số điện thoại không quá 30 ký tự.")]
    public string? Phone { get; set; }

    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Vai trò là bắt buộc.")]
    public string Role { get; set; } = "Customer";

    public string Status { get; set; } = "Active";
}
