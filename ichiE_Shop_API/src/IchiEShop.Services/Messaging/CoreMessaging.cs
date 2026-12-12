using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Contracts.Catalog;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Contracts.Inventory;
using IchiEShop.Services.Services;
using MassTransit;

namespace IchiEShop.Services.Messaging;

/// <summary>Phát sự kiện qua Transactional Outbox của MassTransit (lưu cùng SaveChanges của request / consumer).</summary>
public class OutboxIntegrationEvents : IIntegrationEvents
{
    private readonly IPublishEndpoint _publish;
    public OutboxIntegrationEvents(IPublishEndpoint publish) => _publish = publish;

    public Task PublishAsync<T>(T message) where T : class => _publish.Publish(message);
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

/// <summary>Tồn kho đổi ở Inventory → cập nhật tồn trong bản sao danh mục (hàng đợi <c>core-product-stock-changed</c>).</summary>
public class ProductStockChangedConsumer : IConsumer<ProductStockChanged>
{
    private readonly CatalogReplicaService _replica;
    public ProductStockChangedConsumer(CatalogReplicaService replica) => _replica = replica;
    public Task Consume(ConsumeContext<ProductStockChanged> context)
    {
        var m = context.Message;
        return _replica.ApplyStockAsync(m.ProductId, m.Quantity, m.Variants.ToDictionary(v => v.VariantId, v => v.Quantity), m.Version);
    }
}

/// <summary>Sản phẩm đổi ở Catalog → cập nhật bản sao (hàng đợi <c>core-product-catalog-changed</c>).</summary>
public class ProductCatalogChangedConsumer : IConsumer<ProductCatalogChanged>
{
    private readonly CatalogReplicaService _replica;
    public ProductCatalogChangedConsumer(CatalogReplicaService replica) => _replica = replica;
    public Task Consume(ConsumeContext<ProductCatalogChanged> context) => _replica.ApplyProductAsync(context.Message);
}

/// <summary>Danh mục đổi ở Catalog → cập nhật bản sao (hàng đợi <c>core-category-catalog-changed</c>).</summary>
public class CategoryCatalogChangedConsumer : IConsumer<CategoryCatalogChanged>
{
    private readonly CatalogReplicaService _replica;
    public CategoryCatalogChangedConsumer(CatalogReplicaService replica) => _replica = replica;
    public Task Consume(ConsumeContext<CategoryCatalogChanged> context) => _replica.ApplyCategoryAsync(context.Message);
}

/// <summary>Gửi thư về đơn hàng (hàng đợi <c>core-order-mail-requested</c>) — xem <see cref="OrderMailService"/>.</summary>
public class OrderMailRequestedConsumer : IConsumer<OrderMailRequested>
{
    private readonly OrderMailService _mail;
    public OrderMailRequestedConsumer(OrderMailService mail) => _mail = mail;
    public Task Consume(ConsumeContext<OrderMailRequested> context) =>
        _mail.SendAsync(context.Message, context.CancellationToken);
}

/// <summary>Gửi thư báo khách khi shop trả lời bình luận (hàng đợi <c>core-comment-reply-mail-requested</c>) — xem <see cref="CommentReplyMailService"/>.</summary>
public class CommentReplyMailRequestedConsumer : IConsumer<CommentReplyMailRequested>
{
    private readonly CommentReplyMailService _mail;
    public CommentReplyMailRequestedConsumer(CommentReplyMailService mail) => _mail = mail;
    public Task Consume(ConsumeContext<CommentReplyMailRequested> context) =>
        _mail.SendAsync(context.Message, context.CancellationToken);
}
