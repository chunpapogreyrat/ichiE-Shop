using System.ComponentModel.DataAnnotations;

namespace IchiEShop.WebMvc.Models;

public class CheckoutVm
{
    [Required(ErrorMessage = "Nhập họ tên người nhận.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string RecipientName { get; set; } = "";

    [Required(ErrorMessage = "Nhập số điện thoại.")]
    [RegularExpression(IchiEShop.Application.Common.InputRules.PhonePattern, ErrorMessage = IchiEShop.Application.Common.InputRules.PhoneMessage)]
    public string RecipientPhone { get; set; } = "";

    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string? RecipientEmail { get; set; }

    [StringLength(100, ErrorMessage = "Tỉnh/Thành không quá 100 ký tự.")]
    public string? Province { get; set; }
    public string? District { get; set; }   // chỉ còn cho đơn/địa chỉ cũ — từ 01/07/2025 không còn cấp quận/huyện

    [StringLength(100, ErrorMessage = "Phường/Xã không quá 100 ký tự.")]
    public string? Ward { get; set; }

    [Required(ErrorMessage = "Nhập địa chỉ chi tiết.")]
    [StringLength(255, ErrorMessage = "Địa chỉ không quá 255 ký tự.")]
    public string ShippingAddress { get; set; } = "";

    [StringLength(500, ErrorMessage = "Ghi chú không quá 500 ký tự.")]
    public string? Note { get; set; }

    // Bám data-payment của trang thanh toán: COD / BANK / VNPAY / ZALOPAY (MOMO chỉ còn ở đơn cũ)
    public string PaymentMethod { get; set; } = "COD";

    // Nhãn phương thức vận chuyển (chỉ để lưu vào đơn — phí thật luôn tính server-side theo ngưỡng freeship)
    public string? ShippingMethod { get; set; }

    public string? CouponCode { get; set; }

    /// <summary>Mã của lần mở trang thanh toán này. Bấm "Đặt hàng" hai lần hay gửi lại vì mạng chậm thì API trả về đúng một đơn.</summary>
    public string? RequestId { get; set; }
}
