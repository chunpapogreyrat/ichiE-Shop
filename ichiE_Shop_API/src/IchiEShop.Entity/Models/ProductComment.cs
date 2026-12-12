namespace IchiEShop.Entity.Models;

/// <summary>
/// Bình luận / hỏi đáp dưới sản phẩm. Khác <see cref="Review"/> (chấm sao, chỉ khách đã mua): ai đăng nhập cũng viết được và
/// không ảnh hưởng điểm sản phẩm. Hai cấp: bình luận gốc (<see cref="ParentId"/> null) và các trả lời của nó.
/// </summary>
public class ProductComment
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int? ParentId { get; set; }
    public string UserId { get; set; } = null!;
    public string AuthorName { get; set; } = null!;
    public string Content { get; set; } = null!;
    /// <summary>Người viết là Admin/Staff lúc gửi → hiện tên shop kèm nhãn.</summary>
    public bool IsShop { get; set; }
    /// <summary>"Approved" (đang hiện) | "Hidden" (admin đã ẩn) — cùng bộ giá trị với đánh giá.</summary>
    public string Status { get; set; } = "Approved";
    public DateTime CreatedAt { get; set; }

    public ProductComment? Parent { get; set; }
    public ICollection<ProductComment> Replies { get; set; } = new List<ProductComment>();
}
