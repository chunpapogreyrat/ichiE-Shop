using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class UpdateProfileVm
{
    [Required(ErrorMessage = "Nhập họ và tên.")]
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? DateOfBirth { get; set; }
    public string? Gender { get; set; }
}
