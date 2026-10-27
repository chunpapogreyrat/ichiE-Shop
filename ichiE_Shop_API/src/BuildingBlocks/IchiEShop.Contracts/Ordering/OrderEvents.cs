namespace IchiEShop.Contracts.Ordering;

/// <summary>
/// Core phát khi khách đặt đơn (cùng giao dịch lưu đơn — outbox). Bước đầu của saga đặt hàng: Inventory giữ hàng rồi trả
/// <c>StockReserved</c> hoặc <c>StockReservationFailed</c>. Chỉ gồm dòng hàng MỚI (hàng 2nd ký gửi không qua kho).
/// </summary>
public record OrderPlaced
{
    public required int OrderId { get; init; }
    public required string OrderCode { get; init; }
    public IReadOnlyList<OrderLine> Lines { get; init; } = Array.Empty<OrderLine>();
    public DateTime PlacedAt { get; init; }
}

public record OrderLine
{
    public required int ProductId { get; init; }
    public int? VariantId { get; init; }
    public required int Quantity { get; init; }

    /// <summary>Tên lúc đặt — chỉ để ghi lịch sử kho / báo lỗi dễ đọc.</summary>
    public string? DisplayName { get; init; }
}

/// <summary>Core phát khi đơn bị hủy (khách, admin, hoặc tự hủy vì hết hàng). Inventory trả lại phần đã giữ (nếu có).</summary>
public record OrderCancelled
{
    public required int OrderId { get; init; }
    public required string OrderCode { get; init; }
    public DateTime CancelledAt { get; init; }
}
