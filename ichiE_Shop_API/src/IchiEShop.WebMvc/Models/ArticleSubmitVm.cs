using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class ArticleSubmitVm
{
    [Required(ErrorMessage = "Nhập tiêu đề bài viết.")]
    [StringLength(255, ErrorMessage = "Tiêu đề không quá 255 ký tự.")]
    public string Title { get; set; } = "";

    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Nhập bút danh hiển thị.")]
    [StringLength(100, ErrorMessage = "Bút danh không quá 100 ký tự.")]
    public string AuthorName { get; set; } = "";

    [Required(ErrorMessage = "Nhập nội dung bài viết.")]
    [StringLength(20000, ErrorMessage = "Nội dung không quá 20000 ký tự.")]
    public string Content { get; set; } = "";

    [Required(ErrorMessage = "Nhập email/SĐT liên hệ.")]
    [StringLength(150, ErrorMessage = "Thông tin liên hệ không quá 150 ký tự.")]
    public string Contact { get; set; } = "";
}
