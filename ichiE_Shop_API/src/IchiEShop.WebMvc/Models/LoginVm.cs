using System.ComponentModel.DataAnnotations;
namespace IchiEShop.WebMvc.Models;
public class LoginVm
{
    [Required(ErrorMessage = "Nhập tên đăng nhập.")] public string UserName { get; set; } = "";
    [Required(ErrorMessage = "Nhập mật khẩu.")] public string Password { get; set; } = "";
}
