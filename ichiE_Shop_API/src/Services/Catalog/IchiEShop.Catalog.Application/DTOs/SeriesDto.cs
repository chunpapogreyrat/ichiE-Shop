namespace IchiEShop.Catalog.Application.DTOs;

public class SeriesDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Icon { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Số sản phẩm (chưa xóa) thuộc series — chỉ có ở danh sách.</summary>
    public int ProductCount { get; set; }
}
