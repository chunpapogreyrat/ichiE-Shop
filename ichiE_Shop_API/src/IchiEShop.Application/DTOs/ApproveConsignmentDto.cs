using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class ApproveConsignmentDto
{
    [Range(1, 999999999, ErrorMessage = "Giá bán phải lớn hơn 0.")]
    public decimal UsedPrice { get; set; }

    /// <summary>Slug sản phẩm gốc (tùy chọn): có thì món này hiện thành lựa chọn "Hàng cũ" trên trang sản phẩm đó.
    /// Null = giữ nguyên liên kết hiện tại; chuỗi rỗng = bỏ liên kết.</summary>
    [StringLength(200)]
    public string? BaseProductSlug { get; set; }
}
