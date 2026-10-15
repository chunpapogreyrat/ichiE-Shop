namespace IchiEShop.Application.DTOs;

public class CreateOrderItemDto
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }

    /// <summary>Biến thể hàng mới đã chọn — bắt buộc nếu sản phẩm có biến thể đang bán.</summary>
    public int? VariantId { get; set; }

    /// <summary>Món Chợ 2nd (hàng cũ) đã chọn — số lượng luôn là 1.</summary>
    public int? ConsignmentItemId { get; set; }
}
