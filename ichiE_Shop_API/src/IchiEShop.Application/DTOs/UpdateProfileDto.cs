using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class UpdateProfileDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = null!;
    [RegularExpression(IchiEShop.Application.Common.InputRules.PhonePattern, ErrorMessage = IchiEShop.Application.Common.InputRules.PhoneMessage)]
    public string? Phone { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public bool? Gender { get; set; }
}
