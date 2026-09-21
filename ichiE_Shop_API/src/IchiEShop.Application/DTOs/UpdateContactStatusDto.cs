using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class UpdateContactStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty;
}
