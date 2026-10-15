using System.ComponentModel.DataAnnotations;
namespace IchiEShop.WebMvc.Models;
public class LoginVm
{
    [Required(ErrorMessage = "Nhập tên đăng nhập.")] public string UserName { get; set; } = "";
    [Required(ErrorMessage = "Nhập mật khẩu.")] public string Password { get; set; } = "";
    /// <summary>Ô "Ghi nhớ tôi": bỏ chọn thì phiên kết thúc khi đóng trình duyệt.</summary>
    public bool RememberMe { get; set; }
}
