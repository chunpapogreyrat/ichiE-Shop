using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class UpdateBlogStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty;
}
