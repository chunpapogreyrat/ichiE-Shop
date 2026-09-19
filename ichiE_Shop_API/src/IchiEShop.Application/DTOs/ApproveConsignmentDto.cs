using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class ApproveConsignmentDto
{
    [Range(1, 999999999, ErrorMessage = "Giá bán phải lớn hơn 0.")]
    public decimal UsedPrice { get; set; }
}
