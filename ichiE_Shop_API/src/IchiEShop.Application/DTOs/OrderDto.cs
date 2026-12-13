namespace IchiEShop.Application.DTOs;

public class OrderDto
{
    public int Id { get; set; }
    public string OrderCode { get; set; } = null!;
    public string RecipientName { get; set; } = null!;
    public string? RecipientPhone { get; set; }
    public string ShippingAddress { get; set; } = null!;
    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public string PaymentMethod { get; set; } = null!;
    public string PaymentStatus { get; set; } = null!;
    public string OrderStatus { get; set; } = null!;
    public string? ShippingMethod { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>Đơn trả trước chưa thanh toán: quá giờ này (UTC) đơn tự hủy. Null = không có hạn.</summary>
    public DateTime? PayBefore { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public List<OrderStatusHistoryDto> Histories { get; set; } = new();
}
