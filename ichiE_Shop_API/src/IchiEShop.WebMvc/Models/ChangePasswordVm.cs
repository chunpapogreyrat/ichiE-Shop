using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class ChangePasswordVm
{
    /// <summary>Để trống được khi tài khoản chưa có mật khẩu (tạo bằng Google) — Identity tự kiểm.</summary>
    public string? CurrentPassword { get; set; }

    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Xác nhận mật khẩu mới.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu xác nhận chưa khớp.")]
    public string ConfirmPassword { get; set; } = "";
}
