using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class CreateReviewDto
{
    /// <summary>Lấy từ route <c>/api/products/{productId}/reviews</c>, không nhận từ body.</summary>
    public int ProductId { get; set; }

    [Range(1, 5, ErrorMessage = "Số sao phải từ 1 đến 5.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập nội dung đánh giá.")]
    [StringLength(1000, MinimumLength = 3, ErrorMessage = "Nội dung đánh giá từ 3 đến 1000 ký tự.")]
    public string Content { get; set; } = string.Empty;
}
