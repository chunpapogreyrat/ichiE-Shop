using System.ComponentModel.DataAnnotations;
namespace IchiEShop.WebMvc.Models;
public class RegisterVm
{
    [Required(ErrorMessage = "Nhập họ tên.")] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Nhập tên đăng nhập.")] public string UserName { get; set; } = "";
    [Required, EmailAddress(ErrorMessage = "Email không hợp lệ.")] public string Email { get; set; } = "";
    [Required, MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")] public string Password { get; set; } = "";
    public string? Phone { get; set; }
}
