using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Catalog.Application.DTOs;

/// <summary>Thêm/sửa series (Sprint C1, CNPM FR-09).</summary>
public class SaveSeriesDto
{
    [Required(ErrorMessage = "Tên series là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Tên không quá 120 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Slug là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Slug không quá 120 ký tự.")]
    [RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Slug chỉ gồm chữ thường, số và dấu gạch ngang.")]
    public string Slug { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "Đường dẫn ảnh không quá 255 ký tự.")]
    public string? Icon { get; set; }

    public bool IsActive { get; set; } = true;
}
