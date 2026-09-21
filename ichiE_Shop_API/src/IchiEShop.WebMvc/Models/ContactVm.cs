using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class ContactVm
{
    [Required(ErrorMessage = "Nhập họ tên.")]
    public string FullName { get; set; } = "";

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Subject { get; set; }

    [Required(ErrorMessage = "Nhập nội dung.")]
    public string Message { get; set; } = "";
}
