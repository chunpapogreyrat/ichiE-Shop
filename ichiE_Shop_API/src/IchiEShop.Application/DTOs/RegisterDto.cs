using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class RegisterDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = null!;
    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Tên đăng nhập không quá 100 ký tự.")]
    public string UserName { get; set; } = null!;
    [Required(ErrorMessage = "Email là bắt buộc."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string Email { get; set; } = null!;
    [Required(ErrorMessage = "Mật khẩu là bắt buộc."), MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    [StringLength(100, ErrorMessage = "Mật khẩu không quá 100 ký tự.")]
    public string Password { get; set; } = null!;
    [RegularExpression(IchiEShop.Application.Common.InputRules.PhonePattern, ErrorMessage = IchiEShop.Application.Common.InputRules.PhoneMessage)]
    public string? Phone { get; set; }
}
