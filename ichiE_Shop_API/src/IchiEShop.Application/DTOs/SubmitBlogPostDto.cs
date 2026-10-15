using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class SubmitBlogPostDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn chủ đề.")]
    public int BlogCategoryId { get; set; }
    [Required(ErrorMessage = "Tiêu đề là bắt buộc.")]
    [StringLength(255, ErrorMessage = "Tiêu đề không quá 255 ký tự.")]
    public string Title { get; set; } = null!;
    [StringLength(500, ErrorMessage = "Tóm tắt không quá 500 ký tự.")]
    public string? Excerpt { get; set; }
    [StringLength(20000, ErrorMessage = "Nội dung không quá 20000 ký tự.")]
    public string? Content { get; set; }
    [StringLength(100, ErrorMessage = "Tên người gửi không quá 100 ký tự.")]
    public string? SubmitterName { get; set; }
    [StringLength(150, ErrorMessage = "Thông tin liên hệ không quá 150 ký tự.")]
    public string? SubmitterContact { get; set; }
}
