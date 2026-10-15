using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

public class StockMovementDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public int? VariantId { get; set; }
    public string? VariantName { get; set; }
    public string Type { get; set; } = null!;
    public int Quantity { get; set; }
    public int StockBefore { get; set; }
    public int StockAfter { get; set; }
    public string? SupplierName { get; set; }
    public decimal? UnitCost { get; set; }
    public string? Note { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class StockMovementQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int? ProductId { get; set; }
    /// <summary>Import | Adjust — trống = tất cả.</summary>
    public string? Type { get; set; }
}

/// <summary>Phiếu nhập kho.</summary>
public class StockImportDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chọn sản phẩm.")]
    public int ProductId { get; set; }
    public int? VariantId { get; set; }

    [Range(1, 100_000, ErrorMessage = "Số lượng nhập phải từ 1 đến 100.000.")]
    public int Quantity { get; set; }

    public int? SupplierId { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Giá nhập không hợp lệ.")]
    public decimal? UnitCost { get; set; }

    [StringLength(300)]
    public string? Note { get; set; }
}

/// <summary>Phiếu điều chỉnh: đặt tồn kho về số đếm thực tế (kiểm kê) — bắt buộc ghi lý do.</summary>
public class StockAdjustDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chọn sản phẩm.")]
    public int ProductId { get; set; }
    public int? VariantId { get; set; }

    [Range(0, 100_000, ErrorMessage = "Tồn kho thực tế phải từ 0 đến 100.000.")]
    public int NewQuantity { get; set; }

    [Required(ErrorMessage = "Ghi lý do điều chỉnh (kiểm kê, hư hỏng, thất lạc...).")]
    [StringLength(300)]
    public string Reason { get; set; } = string.Empty;
}
