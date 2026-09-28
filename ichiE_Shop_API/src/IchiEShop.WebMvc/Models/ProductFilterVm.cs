namespace IchiEShop.WebMvc.Models;

/// <summary>Model binding cho query string của trang Sản phẩm (`/Products` và `/Products/Grid`, Sprint B2).
/// Giữ nguyên đúng các giá trị mà `products.html`/JS gốc dùng (category slug, "all", "price" theo khoảng) —
/// việc quy đổi sang tham số cho API (categoryId, minPrice/maxPrice…) nằm ở <c>ProductsController</c>.</summary>
public class ProductFilterVm
{
    public string? Category { get; set; }
    public string? Search { get; set; }
    public string? Grade { get; set; }
    public string? Scale { get; set; }
    public string? Price { get; set; }   // "all" | "under-500" | "500-1500" | "over-1500"
    public string? Sort { get; set; }    // "newest" | "price-asc" | "price-desc" | "rating"
    public int? BrandId { get; set; }
    public int? SeriesId { get; set; }
    public string? Status { get; set; }  // "all" | Available | Sale | New | PreOrder
    public int Page { get; set; } = 1;
}
