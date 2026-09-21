using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class CreateContactDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Subject { get; set; }
    [Required(ErrorMessage = "Nội dung là bắt buộc.")]
    public string Message { get; set; } = null!;
}
