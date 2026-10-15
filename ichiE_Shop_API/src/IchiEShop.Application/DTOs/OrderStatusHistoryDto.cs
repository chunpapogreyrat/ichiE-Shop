namespace IchiEShop.Application.DTOs;

public class OrderStatusHistoryDto
{
    public string Status { get; set; } = null!;
    public string? Note { get; set; }
    public bool IsEstimated { get; set; }
    public DateTime? ChangedAt { get; set; }

    /// <summary>Ai thực hiện bước này: "Khách hàng", "Khách vãng lai", "Hệ thống" hoặc tên + vai trò của Admin/Staff.</summary>
    public string? ChangedBy { get; set; }
}
