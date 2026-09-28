using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class CancelOrderDto
{
    [StringLength(300, ErrorMessage = "Lý do không quá 300 ký tự.")]
    public string? Reason { get; set; }
}
