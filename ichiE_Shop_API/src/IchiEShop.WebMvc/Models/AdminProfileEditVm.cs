using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

/// <summary>Form sửa hồ sơ của chính tài khoản quản trị (email/vai trò chỉ đọc).</summary>
public class AdminProfileEditVm
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Số điện thoại không quá 30 ký tự.")]
    public string? Phone { get; set; }
}
