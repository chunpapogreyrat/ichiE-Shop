using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class UpdateOrderStatusDto
{
    [Required(ErrorMessage = "Trạng thái là bắt buộc.")]
    public string Status { get; set; } = null!;

    public string? Note { get; set; }
}
