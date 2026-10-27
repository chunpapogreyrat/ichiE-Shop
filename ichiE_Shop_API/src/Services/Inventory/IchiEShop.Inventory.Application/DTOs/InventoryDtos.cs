using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Inventory.Application.DTOs;

// Hợp đồng HTTP của Inventory service. Tên trường JSON giữ đúng như khi các API này còn ở Web API cũ — Web MVC đọc bằng
// các lớp cùng hình dạng trong IchiEShop.Application.DTOs nên không phải sửa.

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
    /// <summary>Import | Adjust | Initial | Order | OrderCancel — trống = tất cả.</summary>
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

public class SupplierDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? ContactGroup { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Country { get; set; }
    public DateTime? ContractExpiry { get; set; }
    public string Status { get; set; } = null!;
}

public class SaveSupplierDto
{
    [Required(ErrorMessage = "Tên nhà cung cấp là bắt buộc.")]
    [StringLength(150, ErrorMessage = "Tên không quá 150 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "Nhóm hàng không quá 150 ký tự.")]
    public string? ContactGroup { get; set; }

    [StringLength(255, ErrorMessage = "Địa chỉ không quá 255 ký tự.")]
    public string? Address { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string? Email { get; set; }

    [StringLength(30, ErrorMessage = "Số điện thoại không quá 30 ký tự.")]
    public string? Phone { get; set; }

    [StringLength(100, ErrorMessage = "Quốc gia không quá 100 ký tự.")]
    public string? Country { get; set; }

    public DateTime? ContractExpiry { get; set; }

    public string? Status { get; set; }
}
