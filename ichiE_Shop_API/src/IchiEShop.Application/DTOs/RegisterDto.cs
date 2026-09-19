using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class RegisterDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    public string FullName { get; set; } = null!;
    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    public string UserName { get; set; } = null!;
    [Required, EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = null!;
    [Required, MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    public string Password { get; set; } = null!;
    public string? Phone { get; set; }
}
