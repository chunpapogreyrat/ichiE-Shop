using System.ComponentModel.DataAnnotations;
namespace IchiEShop.WebMvc.Models;
public class RegisterVm
{
    [Required(ErrorMessage = "Nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")] public string FullName { get; set; } = "";

    // auth.html không có field tên đăng nhập riêng — UserName tự lấy từ Email (server tự điền khi trống).
    public string? UserName { get; set; }

    [Required(ErrorMessage = "Nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(100, ErrorMessage = "Email không quá 100 ký tự.")] public string Email { get; set; } = "";
    [Required(ErrorMessage = "Nhập mật khẩu."), MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    [StringLength(100, ErrorMessage = "Mật khẩu không quá 100 ký tự.")] public string Password { get; set; } = "";

    [Required(ErrorMessage = "Nhập lại mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận chưa khớp.")]
    public string ConfirmPassword { get; set; } = "";

    [RegularExpression(IchiEShop.Application.Common.InputRules.PhonePattern, ErrorMessage = IchiEShop.Application.Common.InputRules.PhoneMessage)]
    public string? Phone { get; set; }
}
