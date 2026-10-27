namespace IchiEShop.Catalog.Application.DTOs;

/// <summary>Giá trị Grade/Scale đang thật sự tồn tại trong toàn bộ danh mục (không tính sản phẩm đã xóa mềm) — dùng để dựng
/// dropdown lọc trên trang Sản phẩm mà không cần tải hết sản phẩm về client (xem R10, Sprint B2).</summary>
public class ProductFacetsDto
{
    public IReadOnlyList<string> Grades { get; set; } = new List<string>();
    public IReadOnlyList<string> Scales { get; set; } = new List<string>();
}
