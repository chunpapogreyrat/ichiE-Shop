using IchiEShop.Application.Common;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Contracts.Catalog;
using IchiEShop.Contracts.Inventory;
using IchiEShop.Entity.Models;
using MassTransit;

namespace IchiEShop.Services.Messaging;

/// <summary>Phát sự kiện qua Transactional Outbox của MassTransit (lưu cùng SaveChanges của request / consumer).</summary>
public class OutboxIntegrationEvents : IIntegrationEvents
{
    private readonly IPublishEndpoint _publish;
    public OutboxIntegrationEvents(IPublishEndpoint publish) => _publish = publish;

    public Task PublishAsync<T>(T message) where T : class => _publish.Publish(message);
}

/// <summary>Dựng sự kiện danh mục cho Inventory từ sản phẩm (đã nạp Variants).</summary>
public static class CatalogEvents
{
    public static ProductCatalogChanged From(Product p) => new()
    {
        ProductId = p.Id,
        Name = p.Name,
        Sku = p.SKU,
        SupplierId = p.SupplierId,
        IsDeleted = p.IsDeleted,
        // Tồn hiện tại chỉ được Inventory dùng khi CHƯA có sản phẩm/biến thể này (tồn ban đầu); có rồi thì bỏ qua.
        InitialStock = p.Variants.Count == 0 ? p.StockQuantity : 0,
        Variants = p.Variants.OrderBy(v => v.Position).ThenBy(v => v.Id).Select(v => new CatalogVariant
        {
            VariantId = v.Id,
            Label = VariantPricing.Label(v.Edition, v.Color),
            Sku = v.SKU,
            IsActive = v.IsActive,
            InitialStock = v.StockQuantity
        }).ToList(),
        ChangedAt = DateTime.UtcNow
    };
}

/// <summary>Saga đặt hàng: kho đã giữ hàng (hàng đợi <c>core-stock-reserved</c>).</summary>
public class StockReservedConsumer : IConsumer<StockReserved>
{
    private readonly IOrderService _orders;
    public StockReservedConsumer(IOrderService orders) => _orders = orders;
    public Task Consume(ConsumeContext<StockReserved> context) => _orders.OnStockReservedAsync(context.Message.OrderId);
}

/// <summary>Saga đặt hàng: kho không đủ hàng → đơn tự hủy (hàng đợi <c>core-stock-reservation-failed</c>).</summary>
public class StockReservationFailedConsumer : IConsumer<StockReservationFailed>
{
    private readonly IOrderService _orders;
    public StockReservationFailedConsumer(IOrderService orders) => _orders = orders;
    public Task Consume(ConsumeContext<StockReservationFailed> context) =>
        _orders.OnStockReservationFailedAsync(context.Message.OrderId, context.Message.Reason);
}

/// <summary>Tồn kho đổi ở Inventory → cập nhật bản sao tồn của sản phẩm (hàng đợi <c>core-product-stock-changed</c>).</summary>
public class ProductStockChangedConsumer : IConsumer<ProductStockChanged>
{
    private readonly IProductService _products;
    public ProductStockChangedConsumer(IProductService products) => _products = products;
    public Task Consume(ConsumeContext<ProductStockChanged> context)
    {
        var m = context.Message;
        return _products.ApplyStockAsync(m.ProductId, m.Quantity, m.Variants.ToDictionary(v => v.VariantId, v => v.Quantity), m.Version);
    }
}
