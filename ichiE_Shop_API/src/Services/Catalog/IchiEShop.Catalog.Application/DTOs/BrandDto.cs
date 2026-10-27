namespace IchiEShop.Catalog.Application.DTOs;

public class BrandDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Logo { get; set; }
    public int Position { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Số sản phẩm (chưa xóa) thuộc thương hiệu — chỉ có ở danh sách.</summary>
    public int ProductCount { get; set; }
}
