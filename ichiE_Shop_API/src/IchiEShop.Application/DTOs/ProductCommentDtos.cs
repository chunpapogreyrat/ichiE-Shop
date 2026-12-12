using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace IchiEShop.Application.DTOs;

public class ProductCommentDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string AuthorName { get; set; } = null!;
    public string Content { get; set; } = null!;
    public bool IsShop { get; set; }
    /// <summary>Người viết có đơn đã hoàn tất chứa sản phẩm này.</summary>
    public bool IsBuyer { get; set; }
    /// <summary>Bình luận của chính người đang xem → được xóa.</summary>
    public bool IsMine { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ProductCommentDto> Replies { get; set; } = new();
    /// <summary>Chỉ có trong kết quả gửi trả lời của shop: số khách được báo qua email.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int NotifiedCustomers { get; set; }
}

public class CreateProductCommentDto
{
    [Required(ErrorMessage = "Vui lòng nhập nội dung bình luận.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Nội dung bình luận từ 2 đến 1000 ký tự.")]
    public string Content { get; set; } = string.Empty;

    /// <summary>Trả lời bình luận nào; trống = bình luận mới.</summary>
    public int? ParentId { get; set; }
}

/// <summary>Một bình luận ở trang quản trị; bình luận gốc kèm mọi trả lời (cả đang ẩn).</summary>
public class ProductCommentAdminDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public string AuthorName { get; set; } = null!;
    public string Content { get; set; } = null!;
    public bool IsShop { get; set; }
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    /// <summary>Tin mới nhất trong cuộc trò chuyện là của khách → shop chưa trả lời.</summary>
    public bool Waiting { get; set; }
    public List<ProductCommentAdminDto> Replies { get; set; } = new();
}

public class ProductCommentQueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    /// <summary>waiting (chờ shop trả lời) | hidden (có bình luận đang ẩn) — trống = tất cả.</summary>
    public string? Filter { get; set; }
    public string? Search { get; set; }
}
