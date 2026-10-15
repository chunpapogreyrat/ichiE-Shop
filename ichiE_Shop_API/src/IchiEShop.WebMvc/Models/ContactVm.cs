using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class ContactVm
{
    [Required(ErrorMessage = "Nhập họ tên.")]
    [StringLength(120, ErrorMessage = "Họ tên không quá 120 ký tự.")]
    public string FullName { get; set; } = "";

    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string? Email { get; set; }

    [RegularExpression(IchiEShop.Application.Common.InputRules.PhonePattern, ErrorMessage = IchiEShop.Application.Common.InputRules.PhoneMessage)]
    public string? Phone { get; set; }

    [StringLength(150, ErrorMessage = "Chủ đề không quá 150 ký tự.")]
    public string? Subject { get; set; }

    [Required(ErrorMessage = "Nhập nội dung.")]
    [StringLength(4000, ErrorMessage = "Nội dung không quá 4000 ký tự.")]
    public string Message { get; set; } = "";
}
