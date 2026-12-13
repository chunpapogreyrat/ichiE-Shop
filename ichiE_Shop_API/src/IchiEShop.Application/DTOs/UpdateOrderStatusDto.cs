using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class UpdateOrderStatusDto
{
    [Required(ErrorMessage = "Trạng thái là bắt buộc.")]
    public string Status { get; set; } = null!;

    [StringLength(300, ErrorMessage = "Ghi chú không quá 300 ký tự.")]
    public string? Note { get; set; }
}
