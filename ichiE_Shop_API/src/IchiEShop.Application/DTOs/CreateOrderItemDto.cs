using System.ComponentModel.DataAnnotations;
using IchiEShop.Application.Common;

namespace IchiEShop.Application.DTOs;

public class CreateOrderItemDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Sản phẩm không hợp lệ.")]
    public int ProductId { get; set; }
    [Range(1, InputRules.MaxQuantityPerLine, ErrorMessage = "Số lượng mỗi sản phẩm từ 1 đến 99.")]
    public int Quantity { get; set; }
    /// <summary>Biến thể hàng mới đã chọn — bắt buộc nếu sản phẩm có biến thể đang bán.</summary>
    public int? VariantId { get; set; }
    /// <summary>Món Chợ 2nd (hàng cũ) đã chọn — số lượng luôn là 1.</summary>
    public int? ConsignmentItemId { get; set; }
}
