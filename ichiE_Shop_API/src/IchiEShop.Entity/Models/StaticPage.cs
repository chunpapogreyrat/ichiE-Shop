namespace IchiEShop.Entity.Models;

/// <summary>
/// Trang tĩnh do admin soạn: chính sách bảo mật, điều khoản, đổi trả, vận chuyển, hướng dẫn mua hàng… (CNPM FR-12).
/// Nội dung là văn bản thuần với vài quy ước định dạng đơn giản (xem <c>Application/Common/PageContent</c>),
/// không lưu HTML — tránh chèn mã độc dù người soạn là Staff.
/// </summary>
public class StaticPage
{
    public int Id { get; set; }
    public string Slug { get; set; } = null!;
    public string Title { get; set; } = null!;
    /// <summary>Một câu tóm tắt — hiện dưới tiêu đề và trong thẻ mô tả SEO.</summary>
    public string? Summary { get; set; }
    public string Content { get; set; } = string.Empty;
    /// <summary>Hiện link ở cột "Chính sách" của chân trang.</summary>
    public bool ShowInFooter { get; set; }
    /// <summary>Tắt thì khách không xem được (404) và không hiện ở chân trang.</summary>
    public bool IsPublished { get; set; }
    public int Position { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}
