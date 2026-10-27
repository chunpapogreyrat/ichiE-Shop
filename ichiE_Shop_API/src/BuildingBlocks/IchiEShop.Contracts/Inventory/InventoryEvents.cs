namespace IchiEShop.Contracts.Inventory;

/// <summary>Inventory đã trừ tồn cho toàn bộ đơn (saga đặt hàng thành công).</summary>
public record StockReserved
{
    public required int OrderId { get; init; }
    public required string OrderCode { get; init; }
    public DateTime ReservedAt { get; init; }
}

/// <summary>Không đủ hàng cho ít nhất một dòng → không trừ gì cả; Core tự hủy đơn và ghi lý do.</summary>
public record StockReservationFailed
{
    public required int OrderId { get; init; }
    public required string OrderCode { get; init; }
    public required string Reason { get; init; }
    public DateTime FailedAt { get; init; }
}

/// <summary>
/// Tồn kho của một sản phẩm vừa đổi (nhập, điều chỉnh, giữ hàng cho đơn, trả hàng khi hủy). Core (G4: Catalog) cập nhật
/// bản sao tồn để hiện "còn hàng / hết hàng", lọc, báo cáo. <see cref="Version"/> tăng dần theo từng sản phẩm — bản sao chỉ
/// áp bản mới hơn (sự kiện đến trễ / lặp bị bỏ qua).
/// </summary>
public record ProductStockChanged
{
    public required int ProductId { get; init; }

    /// <summary>Tồn của sản phẩm: có biến thể → tổng tồn các biến thể đang bán; không biến thể → tồn của chính nó.</summary>
    public required int Quantity { get; init; }

    public IReadOnlyList<VariantStock> Variants { get; init; } = Array.Empty<VariantStock>();
    public required long Version { get; init; }
    public DateTime ChangedAt { get; init; }
}

public record VariantStock
{
    public required int VariantId { get; init; }
    public required int Quantity { get; init; }
}
