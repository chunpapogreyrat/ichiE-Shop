using IchiEShop.Contracts.Catalog;
using IchiEShop.Contracts.Inventory;
using IchiEShop.Contracts.Ordering;
using IchiEShop.Inventory.Application.Interfaces;
using IchiEShop.Inventory.Application.Services;
using IchiEShop.Inventory.Domain;
using MassTransit;

namespace IchiEShop.Inventory.Infrastructure.Messaging;

/// <summary>Phát <see cref="ProductStockChanged"/> qua outbox (lưu cùng giao dịch với thay đổi tồn).</summary>
public class StockNotifier : IStockNotifier
{
    private readonly IPublishEndpoint _publish;
    public StockNotifier(IPublishEndpoint publish) => _publish = publish;

    public Task StockChangedAsync(InventoryProduct product) => _publish.Publish(new ProductStockChanged
    {
        ProductId = product.ProductId,
        Quantity = product.TotalQuantity,
        Variants = product.Variants.Select(v => new VariantStock { VariantId = v.VariantId, Quantity = v.Quantity }).ToList(),
        Version = product.Version,
        ChangedAt = DateTime.UtcNow
    });
}

/// <summary>Saga đặt hàng — bước của kho: giữ hàng cho đơn rồi báo kết quả cho Core (hàng đợi <c>inventory-order-placed</c>).</summary>
public class OrderPlacedConsumer : IConsumer<OrderPlaced>
{
    private readonly ReservationService _reservations;
    public OrderPlacedConsumer(ReservationService reservations) => _reservations = reservations;

    public async Task Consume(ConsumeContext<OrderPlaced> context)
    {
        var order = context.Message;
        var reason = await _reservations.ReserveAsync(order);
        if (reason is null)
            await context.Publish(new StockReserved { OrderId = order.OrderId, OrderCode = order.OrderCode, ReservedAt = DateTime.UtcNow });
        else
            await context.Publish(new StockReservationFailed
            {
                OrderId = order.OrderId, OrderCode = order.OrderCode, Reason = reason, FailedAt = DateTime.UtcNow
            });
    }
}

/// <summary>Đơn bị hủy → trả phần hàng đã giữ (hàng đợi <c>inventory-order-cancelled</c>).</summary>
public class OrderCancelledConsumer : IConsumer<OrderCancelled>
{
    private readonly ReservationService _reservations;
    public OrderCancelledConsumer(ReservationService reservations) => _reservations = reservations;

    public Task Consume(ConsumeContext<OrderCancelled> context) => _reservations.ReleaseAsync(context.Message);
}

/// <summary>Sản phẩm tạo/sửa/xóa ở danh mục → cập nhật thông tin trong kho (hàng đợi <c>inventory-product-catalog-changed</c>).</summary>
public class ProductCatalogChangedConsumer : IConsumer<ProductCatalogChanged>
{
    private readonly CatalogSyncService _catalog;
    public ProductCatalogChangedConsumer(CatalogSyncService catalog) => _catalog = catalog;

    public Task Consume(ConsumeContext<ProductCatalogChanged> context) => _catalog.ApplyAsync(context.Message);
}
