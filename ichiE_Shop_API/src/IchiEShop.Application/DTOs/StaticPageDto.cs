using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

/// <summary>Trang tĩnh (CNPM FR-12).</summary>
public class StaticPageDto
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool ShowInFooter { get; set; }
    public bool IsPublished { get; set; }
    public int Position { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Thêm/sửa trang tĩnh.</summary>
public class SaveStaticPageDto
{
    [Required(ErrorMessage = "Tiêu đề là bắt buộc.")]
    [StringLength(150, ErrorMessage = "Tiêu đề không quá 150 ký tự.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Đường dẫn (slug) là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Slug không quá 120 ký tự.")]
    [RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Slug chỉ gồm chữ thường không dấu, số và dấu gạch ngang.")]
    public string Slug { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Tóm tắt không quá 300 ký tự.")]
    public string? Summary { get; set; }

    [Required(ErrorMessage = "Nội dung là bắt buộc.")]
    [StringLength(50_000, ErrorMessage = "Nội dung không quá 50.000 ký tự.")]
    public string Content { get; set; } = string.Empty;

    public bool ShowInFooter { get; set; } = true;
    public bool IsPublished { get; set; } = true;

    [Range(0, 10000, ErrorMessage = "Thứ tự phải từ 0 đến 10.000.")]
    public int Position { get; set; }
}
