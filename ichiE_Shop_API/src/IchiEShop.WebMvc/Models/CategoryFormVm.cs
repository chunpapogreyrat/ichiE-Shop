using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class CategoryFormVm
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Tên danh mục là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Tên danh mục không quá 120 ký tự.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Slug là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Slug không quá 120 ký tự.")]
    [RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Slug chỉ gồm chữ thường, số và dấu gạch ngang.")]
    public string Slug { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Mã không quá 50 ký tự.")]
    public string? Code { get; set; }

    [StringLength(100, ErrorMessage = "Icon không quá 100 ký tự.")]
    public string? Icon { get; set; }

    [StringLength(500, ErrorMessage = "Mô tả không quá 500 ký tự.")]
    public string? Description { get; set; }

    [Range(0, 10000, ErrorMessage = "Thứ tự phải từ 0 đến 10,000.")]
    public int Position { get; set; }

    public bool IsActive { get; set; } = true;

    public int ProductCount { get; set; }
}
