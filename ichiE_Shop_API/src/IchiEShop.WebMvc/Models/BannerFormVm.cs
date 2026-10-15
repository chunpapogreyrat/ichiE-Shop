using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace IchiEShop.WebMvc.Models;

public class BannerFormVm
{
    public int? Id { get; set; }

    [StringLength(255, ErrorMessage = "Mô tả ảnh (Alt) không quá 255 ký tự.")]
    public string? Alt { get; set; }

    [StringLength(255, ErrorMessage = "Liên kết không quá 255 ký tự.")]
    public string? LinkUrl { get; set; }

    [Range(0, 9999, ErrorMessage = "Thứ tự phải từ 0 đến 9999.")]
    public int Position { get; set; }

    public bool IsActive { get; set; } = true;

    public string? CurrentImageUrl { get; set; }

    public IFormFile? File { get; set; }
}
