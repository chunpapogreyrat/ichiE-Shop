namespace IchiEShop.Application.DTOs;

public class OrderStatusHistoryDto
{
    public string Status { get; set; } = null!;
    public string? Note { get; set; }
    public bool IsEstimated { get; set; }
    public DateTime? ChangedAt { get; set; }
}
