namespace IchiEShop.Application.DTOs;

/// <summary>Dòng đánh giá ở trang kiểm duyệt (Sprint C2).</summary>
public class ReviewAdminDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public string? AuthorName { get; set; }
    public int Rating { get; set; }
    public string? Content { get; set; }
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

public class ReviewQueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    /// <summary>Approved | Hidden — trống = tất cả.</summary>
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int? Rating { get; set; }
}

public class SetReviewStatusDto
{
    public string Status { get; set; } = null!;
}
