using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

/// <summary>Đặt lại mật khẩu bằng mã OTP 6 số gửi qua email (cùng hình dạng với DTO của Identity service).</summary>
public class ResetPasswordDto
{
    [Required(ErrorMessage = "Thiếu email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Nhập mã xác nhận trong email.")]
    [RegularExpression(@"^\s*\d{6}\s*$", ErrorMessage = "Mã xác nhận gồm 6 chữ số.")]
    public string Code { get; set; } = null!;

    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = null!;
}
