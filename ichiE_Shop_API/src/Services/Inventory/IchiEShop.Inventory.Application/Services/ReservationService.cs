using IchiEShop.Contracts.Ordering;
using IchiEShop.Inventory.Application.Interfaces;
using IchiEShop.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Inventory.Application.Services;

/// <summary>
/// Phần của Inventory trong saga đặt hàng (microservice G3):
/// <list type="bullet">
/// <item><see cref="ReserveAsync"/> — nhận <c>OrderPlaced</c>: đủ hàng cho MỌI dòng thì trừ tồn tất cả (một giao dịch);
/// thiếu dù một dòng thì không trừ gì và trả lý do. Mỗi đơn chỉ xử lý một lần (bảng StockReservations).</item>
/// <item><see cref="ReleaseAsync"/> — nhận <c>OrderCancelled</c>: trả đúng phần đã giữ cho đơn đó.</item>
/// </list>
/// Hai đơn cùng giữ món cuối cùng lúc: RowVersion của sản phẩm làm một bên lỗi xung đột → MassTransit thử lại bên đó với
/// tồn mới → hết hàng → đơn đó bị từ chối. Không bao giờ bán quá tồn.
/// </summary>
public class ReservationService
{
    private readonly IInventoryDbContext _db;
    private readonly IStockNotifier _notifier;

    public ReservationService(IInventoryDbContext db, IStockNotifier notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    /// <returns>null = đã giữ hàng; chuỗi = lý do không giữ được (đơn sẽ bị hủy).</returns>
    public async Task<string?> ReserveAsync(OrderPlaced order)
    {
        var existing = await _db.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.OrderId == order.OrderId);
        if (existing is not null)
            return existing.Status switch
            {
                ReservationStatuses.Reserved => null,
                ReservationStatuses.Failed => existing.FailReason,
                _ => "Đơn đã bị hủy trước khi kho kịp giữ hàng."
            };

        var productIds = order.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await _db.Products.Include(p => p.Variants)
            .Where(p => productIds.Contains(p.ProductId)).ToListAsync();

        // Gộp các dòng trùng (cùng sản phẩm + biến thể) trước khi so tồn.
        var wanted = order.Lines
            .GroupBy(l => (l.ProductId, l.VariantId))
            .Select(g => (g.Key.ProductId, g.Key.VariantId, Quantity: g.Sum(l => l.Quantity), Name: g.First().DisplayName))
            .ToList();

        var reason = Validate(wanted, products);
        if (reason is not null)
        {
            _db.Reservations.Add(new StockReservation
            {
                OrderId = order.OrderId,
                OrderCode = order.OrderCode,
                Status = ReservationStatuses.Failed,
                FailReason = reason,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            return reason;
        }

        var reservation = new StockReservation
        {
            OrderId = order.OrderId,
            OrderCode = order.OrderCode,
            Status = ReservationStatuses.Reserved,
            CreatedAt = DateTime.UtcNow
        };
        foreach (var line in wanted)
        {
            var product = products.First(p => p.ProductId == line.ProductId);
            var variant = line.VariantId.HasValue ? product.Variants.First(v => v.VariantId == line.VariantId) : null;
            var before = variant?.Quantity ?? product.Quantity;
            if (variant is not null) variant.Quantity -= line.Quantity; else product.Quantity -= line.Quantity;
            product.Touch();
            AddMovement(product.ProductId, variant?.VariantId, MovementTypes.Order, -line.Quantity, before,
                $"Giữ hàng cho đơn {order.OrderCode}", order.OrderCode);
            reservation.Lines.Add(new StockReservationLine
            {
                OrderId = order.OrderId, ProductId = line.ProductId, VariantId = line.VariantId, Quantity = line.Quantity
            });
        }
        _db.Reservations.Add(reservation);
        foreach (var product in products) await _notifier.StockChangedAsync(product);
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task ReleaseAsync(OrderCancelled order)
    {
        var reservation = await _db.Reservations.Include(r => r.Lines).FirstOrDefaultAsync(r => r.OrderId == order.OrderId);
        if (reservation is null)
        {
            // Hủy đến trước khi kịp giữ (sự kiện lệch thứ tự): ghi dấu để lần OrderPlaced tới sau không giữ hàng nữa.
            _db.Reservations.Add(new StockReservation
            {
                OrderId = order.OrderId,
                OrderCode = order.OrderCode,
                Status = ReservationStatuses.Cancelled,
                CreatedAt = DateTime.UtcNow,
                ReleasedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            return;
        }
        if (reservation.Status != ReservationStatuses.Reserved) return;   // thiếu hàng từ đầu / đã trả rồi

        var productIds = reservation.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await _db.Products.Include(p => p.Variants).Where(p => productIds.Contains(p.ProductId)).ToListAsync();
        foreach (var line in reservation.Lines)
        {
            var product = products.FirstOrDefault(p => p.ProductId == line.ProductId);
            if (product is null) continue;
            // Biến thể đã bị xóa khỏi danh mục sau khi bán thì trả vào tồn của sản phẩm.
            var variant = line.VariantId.HasValue ? product.Variants.FirstOrDefault(v => v.VariantId == line.VariantId) : null;
            var before = variant?.Quantity ?? product.Quantity;
            if (variant is not null) variant.Quantity += line.Quantity; else product.Quantity += line.Quantity;
            product.Touch();
            AddMovement(product.ProductId, variant?.VariantId, MovementTypes.OrderCancel, line.Quantity, before,
                $"Trả hàng — đơn {order.OrderCode} đã hủy", order.OrderCode);
        }
        reservation.Status = ReservationStatuses.Released;
        reservation.ReleasedAt = DateTime.UtcNow;
        foreach (var product in products) await _notifier.StockChangedAsync(product);
        await _db.SaveChangesAsync();
    }

    private static string? Validate(List<(int ProductId, int? VariantId, int Quantity, string? Name)> wanted, List<InventoryProduct> products)
    {
        foreach (var line in wanted)
        {
            var name = string.IsNullOrWhiteSpace(line.Name) ? $"Sản phẩm #{line.ProductId}" : line.Name;
            if (line.Quantity < 1) return $"Số lượng của '{name}' không hợp lệ.";
            var product = products.FirstOrDefault(p => p.ProductId == line.ProductId);
            if (product is null || product.IsDeleted) return $"'{name}' không còn trong kho.";
            if (line.VariantId.HasValue)
            {
                var variant = product.Variants.FirstOrDefault(v => v.VariantId == line.VariantId);
                if (variant is null || !variant.IsActive) return $"Phiên bản đã chọn của '{name}' không còn bán.";
                if (variant.Quantity < line.Quantity) return $"'{name}' không đủ tồn kho (còn {Math.Max(0, variant.Quantity)}).";
            }
            else
            {
                if (product.Variants.Any(v => v.IsActive)) return $"Vui lòng chọn phiên bản cho '{name}'.";
                if (product.Quantity < line.Quantity) return $"'{name}' không đủ tồn kho (còn {Math.Max(0, product.Quantity)}).";
            }
        }
        return null;
    }

    private void AddMovement(int productId, int? variantId, string type, int quantity, int before, string note, string reference) =>
        _db.Movements.Add(new StockMovement
        {
            ProductId = productId,
            VariantId = variantId,
            Type = type,
            Quantity = quantity,
            StockBefore = before,
            StockAfter = before + quantity,
            Note = note,
            Reference = reference,
            CreatedBy = "Hệ thống (đơn hàng)",
            CreatedAt = DateTime.UtcNow
        });
}
