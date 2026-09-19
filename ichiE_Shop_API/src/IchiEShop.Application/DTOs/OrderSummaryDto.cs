namespace IchiEShop.Application.DTOs;

public class OrderSummaryDto
{
    public int Id { get; set; }
    public string OrderCode { get; set; } = null!;
    public decimal GrandTotal { get; set; }
    public string OrderStatus { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public int ItemCount { get; set; }
}
