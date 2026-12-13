using System.ComponentModel.DataAnnotations;
using IchiEShop.Application.Common;

namespace IchiEShop.Application.DTOs;

public class CreateOrderDto
{
    [Required(ErrorMessage = "Tên người nhận là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Tên người nhận không quá 100 ký tự.")]
    public string RecipientName { get; set; } = null!;
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string? RecipientEmail { get; set; }
    [Required(ErrorMessage = "Số điện thoại là bắt buộc.")]
    [RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage)]
    public string RecipientPhone { get; set; } = null!;
    [Required(ErrorMessage = "Địa chỉ giao hàng là bắt buộc.")]
    [StringLength(255, ErrorMessage = "Địa chỉ giao hàng không quá 255 ký tự.")]
    public string ShippingAddress { get; set; } = null!;
    [StringLength(100, ErrorMessage = "Tỉnh/Thành không quá 100 ký tự.")]
    public string? Province { get; set; }
    [StringLength(100, ErrorMessage = "Quận/Huyện không quá 100 ký tự.")]
    public string? District { get; set; }
    [StringLength(100, ErrorMessage = "Phường/Xã không quá 100 ký tự.")]
    public string? Ward { get; set; }
    [StringLength(500, ErrorMessage = "Ghi chú không quá 500 ký tự.")]
    public string? Note { get; set; }
    /// <summary>COD / BANK / MOMO / VNPAY / ZALOPAY (xem <see cref="PaymentMethods"/>); rỗng = COD, mã lạ bị từ chối.</summary>
    public string? PaymentMethod { get; set; }
    [StringLength(50, ErrorMessage = "Phương thức vận chuyển không quá 50 ký tự.")]
    public string? ShippingMethod { get; set; }
    [StringLength(50, ErrorMessage = "Mã giảm giá không quá 50 ký tự.")]
    public string? CouponCode { get; set; }
    public string? UserId { get; set; }
    /// <summary>Mã của lần đặt (tùy chọn). Gửi lại cùng mã, vd khách bấm "Đặt hàng" hai lần, thì nhận lại đơn đã tạo.</summary>
    [RegularExpression("^[A-Za-z0-9]{16,64}$", ErrorMessage = "Mã lần đặt hàng không hợp lệ.")]
    public string? RequestId { get; set; }
    [MinLength(1, ErrorMessage = "Giỏ hàng phải có ít nhất 1 sản phẩm.")]
    [MaxLength(50, ErrorMessage = "Một đơn tối đa 50 dòng hàng.")]
    public List<CreateOrderItemDto> Items { get; set; } = new();
}
