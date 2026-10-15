namespace IchiEShop.Application.Common;

/// <summary>Quy tắc tồn kho dùng chung (Dashboard "N mẫu sắp hết" và báo cáo tồn thấp ở trang Doanh thu — Sprint B7).</summary>
public static class InventoryRules
{
    /// <summary>Tồn kho ≤ ngưỡng này được coi là "sắp hết" (0 = hết hàng).</summary>
    public const int LowStockThreshold = 5;
}
