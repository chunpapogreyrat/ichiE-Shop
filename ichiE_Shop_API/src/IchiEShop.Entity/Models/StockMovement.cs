namespace IchiEShop.Entity.Models;

/// <summary>
/// Một lần thay đổi tồn kho do người quản lý thực hiện (Sprint C4, CNPM FR-10): nhập kho từ nhà phân phối hoặc điều chỉnh
/// (kiểm kê, hư hỏng, thất lạc). Bán hàng/hủy đơn vẫn tự trừ/hoàn kho trong OrderService và có lịch sử riêng ở đơn hàng.
/// </summary>
public class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    /// <summary>"Import" (nhập kho) | "Adjust" (điều chỉnh).</summary>
    public string Type { get; set; } = null!;
    /// <summary>Số lượng thay đổi: dương = tăng, âm = giảm.</summary>
    public int Quantity { get; set; }
    public int StockBefore { get; set; }
    public int StockAfter { get; set; }
    public int? SupplierId { get; set; }
    public decimal? UnitCost { get; set; }
    public string? Note { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public Product Product { get; set; } = null!;
    public Supplier? Supplier { get; set; }
}
