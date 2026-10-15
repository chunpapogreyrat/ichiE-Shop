namespace IchiEShop.Application.DTOs;

/// <summary>
/// Báo cáo doanh thu tính từ đơn hàng thật. Doanh thu = tổng GrandTotal của đơn <c>Completed</c>,
/// gom theo tháng tạo đơn (chưa có ngày hoàn tất riêng). Đơn <c>Cancelled</c> không tính vào đâu cả ngoài "tổng đơn".
/// </summary>
public class RevenueReportDto
{
    public int MonthsCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public int CompletedOrders { get; set; }
    public int TotalOrders { get; set; }
    public decimal AverageOrderValue { get; set; }

    /// <summary>Giá trị các đơn chưa hoàn tất và chưa hủy (Pending/Confirmed/Delivering) — doanh thu dự kiến.</summary>
    public decimal PipelineRevenue { get; set; }
    public int PipelineOrders { get; set; }

    public List<RevenueMonthDto> Months { get; set; } = new();

    /// <summary>Sản phẩm bán chạy trong cùng cửa sổ thời gian — cộng dòng hàng của đơn <c>Completed</c> (Sprint B7).</summary>
    public List<TopProductDto> TopProducts { get; set; } = new();

    /// <summary>Sản phẩm còn bán có tồn kho ≤ <see cref="LowStockThreshold"/>, ít nhất lên đầu (Sprint B7).</summary>
    public List<LowStockProductDto> LowStock { get; set; } = new();
    public int LowStockThreshold { get; set; }
}

public class TopProductDto
{
    public int? ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public string? SKU { get; set; }
    public string? ImageUrl { get; set; }
    public int QuantitySold { get; set; }
    /// <summary>Tổng tiền hàng (số lượng × đơn giá lúc bán), trước giảm giá/phí ship của cả đơn.</summary>
    public decimal Revenue { get; set; }
}

public class LowStockProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? SKU { get; set; }
    public string? ImageUrl { get; set; }
    public int StockQuantity { get; set; }
    public int SoldCount { get; set; }
}

public class RevenueMonthDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Revenue { get; set; }
    public int CompletedOrders { get; set; }
    public int TotalOrders { get; set; }

    /// <summary>% tăng/giảm doanh thu so với tháng liền trước; null khi tháng trước không có doanh thu.</summary>
    public decimal? GrowthPercent { get; set; }
}
