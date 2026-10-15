using System.ComponentModel.DataAnnotations;
using IchiEShop.Application.Common;

namespace IchiEShop.Application.DTOs;

public class CreateContactDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Họ tên không quá 120 ký tự.")]
    public string FullName { get; set; } = null!;
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string? Email { get; set; }
    [RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage)]
    public string? Phone { get; set; }
    [StringLength(150, ErrorMessage = "Chủ đề không quá 150 ký tự.")]
    public string? Subject { get; set; }
    [Required(ErrorMessage = "Nội dung là bắt buộc.")]
    [StringLength(4000, ErrorMessage = "Nội dung không quá 4000 ký tự.")]
    public string Message { get; set; } = null!;
}
