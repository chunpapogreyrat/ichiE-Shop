using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Models;

/// <summary>Một trang bình luận của sản phẩm (partial _ProductComments — dùng cho lần tải đầu, "Xem thêm" và sau khi gửi).</summary>
public class ProductCommentsVm
{
    public int ProductId { get; set; }
    public bool IsAuthenticated { get; set; }
    public PagedResult<ProductCommentDto> Comments { get; set; } = new();
}
