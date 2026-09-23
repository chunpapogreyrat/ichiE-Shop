using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class UpdateProfileDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    public string FullName { get; set; } = null!;
    public string? Phone { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public bool? Gender { get; set; }
}
