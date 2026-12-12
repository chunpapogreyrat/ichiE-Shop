using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Models;

/// <summary>Một trang bình luận của sản phẩm (partial _ProductComments — dùng cho lần tải đầu, "Xem thêm" và sau khi gửi).</summary>
public class ProductCommentsVm
{
    public int ProductId { get; set; }
    public bool IsAuthenticated { get; set; }
    public PagedResult<ProductCommentDto> Comments { get; set; } = new();

    /// <summary>Câu nối sau "Đã gửi trả lời…" để shop biết khách có được báo qua email hay không.</summary>
    public static string NotifiedText(ProductCommentDto? sent) => sent?.NotifiedCustomers switch
    {
        null or 0 => "",
        1 => " Khách sẽ nhận được email báo.",
        var n => $" {n} khách sẽ nhận được email báo."
    };
}
