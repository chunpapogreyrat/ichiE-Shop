using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class CheckoutVm
{
    [Required(ErrorMessage = "Nhập họ tên người nhận.")]
    public string RecipientName { get; set; } = "";

    [Required(ErrorMessage = "Nhập số điện thoại.")]
    public string RecipientPhone { get; set; } = "";

    public string? RecipientEmail { get; set; }

    public string? Province { get; set; }
    public string? District { get; set; }

    [Required(ErrorMessage = "Nhập địa chỉ chi tiết.")]
    public string ShippingAddress { get; set; } = "";

    public string? Note { get; set; }

    // Bám data-payment của checkout.html: COD / BANK / MOMO / VNPAY
    public string PaymentMethod { get; set; } = "COD";

    // Nhãn phương thức vận chuyển (chỉ để lưu vào đơn — phí thật luôn tính server-side theo ngưỡng freeship)
    public string? ShippingMethod { get; set; }

    public string? CouponCode { get; set; }
}
