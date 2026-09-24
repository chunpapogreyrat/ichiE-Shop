using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class ConsignmentSubmitVm
{
    [Required(ErrorMessage = "Nhập tên món đồ.")]
    public string ItemName { get; set; } = "";

    public string? CategoryCode { get; set; }

    [Required(ErrorMessage = "Chọn tình trạng.")]
    public string Condition { get; set; } = "";

    public string? Price { get; set; }

    public string? Desc { get; set; }

    [Required(ErrorMessage = "Nhập họ tên.")]
    public string ContactName { get; set; } = "";

    [Required(ErrorMessage = "Nhập SĐT/Email liên hệ.")]
    public string Contact { get; set; } = "";
}
