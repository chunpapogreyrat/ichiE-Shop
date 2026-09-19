namespace IchiEShop.Application.DTOs;

public class OrderAdminListDto
{
    public int Id { get; set; }
    public string OrderCode { get; set; } = null!;
    public string RecipientName { get; set; } = null!;
    public string RecipientPhone { get; set; } = null!;
    public decimal GrandTotal { get; set; }
    public string PaymentStatus { get; set; } = null!;
    public string OrderStatus { get; set; } = null!;
    public int ItemCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
