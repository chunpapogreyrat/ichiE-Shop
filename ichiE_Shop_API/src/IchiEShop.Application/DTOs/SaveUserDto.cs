using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

/// <summary>Tạo tài khoản mới (Admin). Email dùng làm tên đăng nhập.</summary>
public class CreateUserDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email là bắt buộc.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Số điện thoại không quá 30 ký tự.")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vai trò là bắt buộc.")]
    public string Role { get; set; } = "Customer";

    public string? Status { get; set; }
}

/// <summary>Sửa tài khoản: không đổi email/mật khẩu (mật khẩu do người dùng tự đổi).</summary>
public class UpdateUserDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Số điện thoại không quá 30 ký tự.")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Vai trò là bắt buộc.")]
    public string Role { get; set; } = "Customer";

    public string? Status { get; set; }
}
