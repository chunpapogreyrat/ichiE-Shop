namespace IchiEShop.Entity.Models;

public class OrderStatusHistory
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Status { get; set; } = null!;
    public string? Note { get; set; }
    public bool IsEstimated { get; set; }
    public DateTime? ChangedAt { get; set; }
    public string? ChangedBy { get; set; }
    public Order Order { get; set; } = null!;
}
