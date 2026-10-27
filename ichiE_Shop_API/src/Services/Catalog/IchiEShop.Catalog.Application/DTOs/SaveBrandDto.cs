using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Catalog.Application.DTOs;

/// <summary>Thêm/sửa thương hiệu (Sprint C1, CNPM FR-09).</summary>
public class SaveBrandDto
{
    [Required(ErrorMessage = "Tên thương hiệu là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Tên không quá 120 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Slug là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Slug không quá 120 ký tự.")]
    [RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Slug chỉ gồm chữ thường, số và dấu gạch ngang.")]
    public string Slug { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "Đường dẫn ảnh không quá 255 ký tự.")]
    public string? Logo { get; set; }

    [Range(0, 10000, ErrorMessage = "Thứ tự phải từ 0 đến 10.000.")]
    public int Position { get; set; }

    public bool IsActive { get; set; } = true;
}
