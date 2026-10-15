using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class ConsignmentSubmitVm
{
    [Required(ErrorMessage = "Nhập tên món đồ.")]
    [StringLength(220, ErrorMessage = "Tên món đồ không quá 220 ký tự.")]
    public string ItemName { get; set; } = "";

    public string? CategoryCode { get; set; }

    [Required(ErrorMessage = "Chọn tình trạng.")]
    public string Condition { get; set; } = "";

    public string? Price { get; set; }

    [StringLength(1000, ErrorMessage = "Mô tả không quá 1000 ký tự.")]
    public string? Desc { get; set; }

    [Required(ErrorMessage = "Nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string ContactName { get; set; } = "";

    [Required(ErrorMessage = "Nhập SĐT/Email liên hệ.")]
    [StringLength(150, ErrorMessage = "Thông tin liên hệ không quá 150 ký tự.")]
    public string Contact { get; set; } = "";
}
