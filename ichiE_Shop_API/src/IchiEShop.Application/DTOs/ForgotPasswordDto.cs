using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class ForgotPasswordDto
{
    [Required(ErrorMessage = "Nhập email đã đăng ký."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = null!;
}
