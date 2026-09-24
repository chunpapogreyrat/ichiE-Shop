using System.ComponentModel.DataAnnotations;
namespace IchiEShop.WebMvc.Models;
public class ResetPasswordVm
{
    [Required(ErrorMessage = "Thiếu email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Thiếu mã đặt lại mật khẩu.")]
    public string Token { get; set; } = "";

    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Nhập lại mật khẩu mới.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu xác nhận chưa khớp.")]
    public string ConfirmPassword { get; set; } = "";
}
