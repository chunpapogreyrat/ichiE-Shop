using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class UpdateConsignmentStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty;
}
