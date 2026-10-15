using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class UpdateProfileVm
{
    [Required(ErrorMessage = "Nhập họ và tên.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = "";
    [RegularExpression(IchiEShop.Application.Common.InputRules.PhonePattern, ErrorMessage = IchiEShop.Application.Common.InputRules.PhoneMessage)]
    public string? Phone { get; set; }
    public string? DateOfBirth { get; set; }
    public string? Gender { get; set; }
}
