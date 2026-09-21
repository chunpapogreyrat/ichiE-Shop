using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class CheckoutVm
{
    [Required(ErrorMessage = "Nhập họ tên người nhận.")]
    public string RecipientName { get; set; } = "";

    [Required(ErrorMessage = "Nhập số điện thoại.")]
    public string RecipientPhone { get; set; } = "";

    public string? RecipientEmail { get; set; }

    [Required(ErrorMessage = "Nhập địa chỉ giao hàng.")]
    public string ShippingAddress { get; set; } = "";

    public string? Note { get; set; }

    public string PaymentMethod { get; set; } = "COD";

    public string? CouponCode { get; set; }
}
