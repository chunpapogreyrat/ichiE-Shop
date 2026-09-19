using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class CreateOrderDto
{
    [Required(ErrorMessage = "Tên người nhận là bắt buộc.")]
    public string RecipientName { get; set; } = null!;
    public string? RecipientEmail { get; set; }
    [Required(ErrorMessage = "Số điện thoại là bắt buộc.")]
    public string RecipientPhone { get; set; } = null!;
    [Required(ErrorMessage = "Địa chỉ giao hàng là bắt buộc.")]
    public string ShippingAddress { get; set; } = null!;
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? Ward { get; set; }
    public string? Note { get; set; }
    public string? PaymentMethod { get; set; }
    public string? ShippingMethod { get; set; }
    public string? CouponCode { get; set; }
    public string? UserId { get; set; }
    [MinLength(1, ErrorMessage = "Giỏ hàng phải có ít nhất 1 sản phẩm.")]
    public List<CreateOrderItemDto> Items { get; set; } = new();
}
