namespace IchiEShop.Contracts.Ordering;

/// <summary>
/// Core phát khi lượt bán thay đổi: đặt đơn (+số lượng, kể cả hàng 2nd), hủy đơn (−). Catalog cộng vào SoldCount (sắp
/// "Bán chạy"). Inbox của MassTransit bảo đảm mỗi sự kiện chỉ cộng một lần.
/// </summary>
public record ProductSalesChanged
{
    public required int OrderId { get; init; }
    public IReadOnlyList<ProductSalesDelta> Items { get; init; } = Array.Empty<ProductSalesDelta>();
    public DateTime ChangedAt { get; init; }
}

public record ProductSalesDelta
{
    public required int ProductId { get; init; }

    /// <summary>Dương = bán thêm; âm = đơn hủy trả lại.</summary>
    public required int QuantityDelta { get; init; }
}

/// <summary>
/// Core phát khi một đánh giá được thêm / ẩn / hiện lại: Catalog cập nhật điểm trung bình và số lượt đánh giá theo kiểu cộng
/// dồn (giữ số liệu mẫu ban đầu của thiết kế).
/// </summary>
public record ProductRatingAdjusted
{
    public required int ProductId { get; init; }
    public required int Rating { get; init; }

    /// <summary>+1 thêm / hiện lại; −1 ẩn / xóa.</summary>
    public required int CountDelta { get; init; }
    public DateTime ChangedAt { get; init; }
}
