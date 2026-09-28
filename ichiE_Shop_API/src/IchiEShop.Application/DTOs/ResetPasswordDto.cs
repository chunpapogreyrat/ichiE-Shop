using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class ResetPasswordDto
{
    [Required(ErrorMessage = "Thiếu email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Thiếu mã đặt lại mật khẩu.")]
    public string Token { get; set; } = null!;

    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = null!;
}
