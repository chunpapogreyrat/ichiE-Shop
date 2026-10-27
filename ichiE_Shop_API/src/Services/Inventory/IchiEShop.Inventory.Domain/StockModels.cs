namespace IchiEShop.Inventory.Domain;

/// <summary>
/// Sản phẩm trong kho. Id = Id sản phẩm ở danh mục (Core; G4: Catalog) — tên, SKU, nhà cung cấp, biến thể được đồng bộ
/// từ sự kiện <c>ProductCatalogChanged</c>. Inventory là nơi DUY NHẤT quyết định tồn kho.
/// </summary>
public class InventoryProduct
{
    public int ProductId { get; set; }
    public string Name { get; set; } = null!;
    public string Sku { get; set; } = null!;
    public int? SupplierId { get; set; }
    public bool IsDeleted { get; set; }

    /// <summary>Tồn của sản phẩm KHÔNG có biến thể. Sản phẩm có biến thể dùng tồn từng biến thể.</summary>
    public int Quantity { get; set; }

    /// <summary>Tăng mỗi lần tồn đổi — gửi kèm <c>ProductStockChanged</c> để bản sao ở service khác bỏ qua sự kiện cũ.</summary>
    public long Version { get; set; }

    /// <summary>Khóa lạc quan: hai đơn cùng giữ món cuối → một bên lỗi xung đột và được thử lại với tồn mới.</summary>
    public byte[] RowVersion { get; set; } = null!;

    public List<InventoryVariant> Variants { get; set; } = new();

    public bool HasVariants => Variants.Count > 0;

    /// <summary>Tồn hiển thị: có biến thể → tổng các biến thể đang bán; không → tồn của chính nó.</summary>
    public int TotalQuantity => HasVariants ? Variants.Where(v => v.IsActive).Sum(v => v.Quantity) : Quantity;

    /// <summary>Đánh dấu tồn vừa đổi (cũng làm đổi RowVersion của dòng sản phẩm khi chỉ biến thể đổi).</summary>
    public void Touch() => Version++;
}

public class InventoryVariant
{
    public int VariantId { get; set; }
    public int ProductId { get; set; }
    public string Label { get; set; } = null!;
    public string? Sku { get; set; }
    public bool IsActive { get; set; } = true;
    public int Quantity { get; set; }
    public InventoryProduct Product { get; set; } = null!;
}

/// <summary>Một lần thay đổi tồn kho — có đủ lịch sử: ai, khi nào, trước/sau bao nhiêu, vì sao.</summary>
public class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int? VariantId { get; set; }

    /// <summary><see cref="MovementTypes"/>.</summary>
    public string Type { get; set; } = null!;

    /// <summary>Số lượng thay đổi: dương = tăng, âm = giảm.</summary>
    public int Quantity { get; set; }
    public int StockBefore { get; set; }
    public int StockAfter { get; set; }
    public int? SupplierId { get; set; }
    public decimal? UnitCost { get; set; }
    public string? Note { get; set; }

    /// <summary>Mã đơn với phiếu giữ / trả hàng theo đơn.</summary>
    public string? Reference { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public static class MovementTypes
{
    public const string Import = "Import";         // nhập kho (admin)
    public const string Adjust = "Adjust";         // điều chỉnh theo kiểm kê (admin)
    public const string Initial = "Initial";       // tồn ban đầu khi sản phẩm/biến thể mới vào kho
    public const string Order = "Order";           // giữ hàng cho đơn (saga)
    public const string OrderCancel = "OrderCancel"; // trả hàng khi đơn bị hủy
}

/// <summary>Phần hàng đã giữ cho một đơn — để trả đúng phần đó khi đơn bị hủy, và để xử lý mỗi đơn đúng một lần.</summary>
public class StockReservation
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = null!;

    /// <summary><see cref="ReservationStatuses"/>.</summary>
    public string Status { get; set; } = null!;
    public string? FailReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public List<StockReservationLine> Lines { get; set; } = new();
}

public class StockReservationLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public int Quantity { get; set; }
}

public static class ReservationStatuses
{
    public const string Reserved = "Reserved";     // đã trừ tồn
    public const string Failed = "Failed";         // thiếu hàng, không trừ gì
    public const string Released = "Released";     // đơn hủy, đã trả hàng
    public const string Cancelled = "Cancelled";   // đơn hủy trước khi kịp giữ hàng (sự kiện đến lệch thứ tự)
}

public class Supplier
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? ContactGroup { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Country { get; set; }
    public DateTime? ContractExpiry { get; set; }
    public string Status { get; set; } = "Đang nhập";
}
