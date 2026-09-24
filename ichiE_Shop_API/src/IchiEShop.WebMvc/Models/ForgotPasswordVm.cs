using System.ComponentModel.DataAnnotations;
namespace IchiEShop.WebMvc.Models;
public class ForgotPasswordVm
{
    [Required(ErrorMessage = "Nhập email đã đăng ký."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = "";
}
