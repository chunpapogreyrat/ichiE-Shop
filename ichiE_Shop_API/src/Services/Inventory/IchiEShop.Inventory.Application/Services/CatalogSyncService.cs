using IchiEShop.Contracts.Catalog;
using IchiEShop.Inventory.Application.Interfaces;
using IchiEShop.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Inventory.Application.Services;

/// <summary>
/// Giữ thông tin sản phẩm / biến thể trong kho khớp với danh mục (sự kiện <c>ProductCatalogChanged</c>). Sản phẩm hoặc
/// biến thể MỚI với kho → nhận tồn ban đầu (phiếu "Nhập ban đầu"); đã có → chỉ cập nhật tên/SKU/nhà cung cấp/trạng thái,
/// KHÔNG đổi tồn (tồn chỉ đổi qua nhập/điều chỉnh/đơn hàng). Biến thể bị xóa khỏi danh mục được giữ lại nhưng tắt (lịch
/// sử kho vẫn có tên). Áp lại cùng một sự kiện nhiều lần cho kết quả như một lần.
/// </summary>
public class CatalogSyncService
{
    private readonly IInventoryDbContext _db;
    private readonly IStockNotifier _notifier;

    public CatalogSyncService(IInventoryDbContext db, IStockNotifier notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    public async Task ApplyAsync(ProductCatalogChanged change)
    {
        var product = await _db.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.ProductId == change.ProductId);
        if (product is null)
        {
            product = new InventoryProduct
            {
                ProductId = change.ProductId,
                Quantity = change.Variants.Count == 0 ? Math.Max(0, change.InitialStock) : 0
            };
            _db.Products.Add(product);
            if (product.Quantity > 0)
                AddInitial(product.ProductId, null, product.Quantity);
        }

        product.Name = change.Name;
        product.Sku = change.Sku;
        product.SupplierId = change.SupplierId;
        product.IsDeleted = change.IsDeleted;

        var incoming = change.Variants.Select(v => v.VariantId).ToHashSet();
        foreach (var v in change.Variants)
        {
            var existing = product.Variants.FirstOrDefault(x => x.VariantId == v.VariantId);
            if (existing is null)
            {
                existing = new InventoryVariant { VariantId = v.VariantId, Quantity = Math.Max(0, v.InitialStock) };
                product.Variants.Add(existing);
                if (existing.Quantity > 0) AddInitial(product.ProductId, v.VariantId, existing.Quantity);
            }
            existing.Label = v.Label;
            existing.Sku = v.Sku;
            existing.IsActive = v.IsActive;
        }
        foreach (var removed in product.Variants.Where(v => !incoming.Contains(v.VariantId)))
            removed.IsActive = false;

        product.Touch();
        await _notifier.StockChangedAsync(product);
        await _db.SaveChangesAsync();
    }

    private void AddInitial(int productId, int? variantId, int quantity) => _db.Movements.Add(new StockMovement
    {
        ProductId = productId,
        VariantId = variantId,
        Type = MovementTypes.Initial,
        Quantity = quantity,
        StockBefore = 0,
        StockAfter = quantity,
        Note = "Tồn ban đầu khi sản phẩm vào kho",
        CreatedBy = "Hệ thống (danh mục)",
        CreatedAt = DateTime.UtcNow
    });
}
