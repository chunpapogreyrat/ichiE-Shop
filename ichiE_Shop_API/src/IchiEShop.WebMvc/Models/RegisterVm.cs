using System.ComponentModel.DataAnnotations;
namespace IchiEShop.WebMvc.Models;
public class RegisterVm
{
    [Required(ErrorMessage = "Nhập họ tên.")] public string FullName { get; set; } = "";

    // auth.html không có field tên đăng nhập riêng — UserName tự lấy từ Email (server tự điền khi trống).
    public string? UserName { get; set; }

    [Required, EmailAddress(ErrorMessage = "Email không hợp lệ.")] public string Email { get; set; } = "";
    [Required, MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")] public string Password { get; set; } = "";

    [Required(ErrorMessage = "Nhập lại mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận chưa khớp.")]
    public string ConfirmPassword { get; set; } = "";

    public string? Phone { get; set; }
}
