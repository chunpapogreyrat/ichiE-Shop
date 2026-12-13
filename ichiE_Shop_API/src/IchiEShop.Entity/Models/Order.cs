using IchiEShop.Entity.Common;

namespace IchiEShop.Entity.Models;

public class Order : AuditableEntity
{
    public int Id { get; set; }
    public string OrderCode { get; set; } = null!;
    public string? UserId { get; set; }
    public int? CouponId { get; set; }
    public string RecipientName { get; set; } = null!;
    public string? RecipientEmail { get; set; }
    public string RecipientPhone { get; set; } = null!;
    public string ShippingAddress { get; set; } = null!;
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? Ward { get; set; }
    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public string PaymentMethod { get; set; } = "COD";
    public string PaymentStatus { get; set; } = "Unpaid";
    public string OrderStatus { get; set; } = "Pending";
    public string? ShippingMethod { get; set; }
    public string? Note { get; set; }
    /// <summary>Mã của lần bấm "Đặt hàng" (trang Thanh toán gửi kèm). Duy nhất: gửi lại cùng mã thì nhận lại đơn cũ, không tạo đơn thứ hai.</summary>
    public string? RequestId { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public Coupon? Coupon { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<OrderStatusHistory> Histories { get; set; } = new List<OrderStatusHistory>();
}
