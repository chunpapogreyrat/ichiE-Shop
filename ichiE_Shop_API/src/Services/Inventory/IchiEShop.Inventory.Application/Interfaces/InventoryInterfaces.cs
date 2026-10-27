using IchiEShop.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Inventory.Application.Interfaces;

/// <summary>CSDL riêng của Inventory service (<c>IchiE_Inventory</c>).</summary>
public interface IInventoryDbContext
{
    DbSet<InventoryProduct> Products { get; }
    DbSet<InventoryVariant> Variants { get; }
    DbSet<StockMovement> Movements { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<StockReservation> Reservations { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Báo cho service khác biết tồn của một sản phẩm vừa đổi (sự kiện <c>ProductStockChanged</c>). Ghi vào outbox — phải gọi
/// TRƯỚC SaveChangesAsync để sự kiện được lưu cùng giao dịch với thay đổi tồn.
/// </summary>
public interface IStockNotifier
{
    Task StockChangedAsync(InventoryProduct product);
}
