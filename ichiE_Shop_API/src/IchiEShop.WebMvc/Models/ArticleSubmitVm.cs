using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class ArticleSubmitVm
{
    [Required(ErrorMessage = "Nhập tiêu đề bài viết.")]
    public string Title { get; set; } = "";

    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Nhập bút danh hiển thị.")]
    public string AuthorName { get; set; } = "";

    [Required(ErrorMessage = "Nhập nội dung bài viết.")]
    public string Content { get; set; } = "";

    [Required(ErrorMessage = "Nhập email/SĐT liên hệ.")]
    public string Contact { get; set; } = "";
}
