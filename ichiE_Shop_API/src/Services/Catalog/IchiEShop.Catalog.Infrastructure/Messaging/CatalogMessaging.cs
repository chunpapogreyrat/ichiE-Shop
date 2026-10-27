using IchiEShop.Catalog.Application.Interfaces;
using IchiEShop.Contracts.Inventory;
using IchiEShop.Contracts.Ordering;
using MassTransit;

namespace IchiEShop.Catalog.Infrastructure.Messaging;

/// <summary>Phát sự kiện qua Transactional Outbox của MassTransit (lưu cùng SaveChanges của request / consumer).</summary>
public class OutboxIntegrationEvents : IIntegrationEvents
{
    private readonly IPublishEndpoint _publish;
    public OutboxIntegrationEvents(IPublishEndpoint publish) => _publish = publish;
    public Task PublishAsync<T>(T message) where T : class => _publish.Publish(message);
}

/// <summary>Tồn kho đổi ở Inventory → bản sao tồn của Catalog (hàng đợi <c>catalog-product-stock-changed</c>).</summary>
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

/// <summary>Lượt bán đổi ở Core (đặt / hủy đơn) → SoldCount (hàng đợi <c>catalog-product-sales-changed</c>).</summary>
public class ProductSalesChangedConsumer : IConsumer<ProductSalesChanged>
{
    private readonly IProductService _products;
    public ProductSalesChangedConsumer(IProductService products) => _products = products;
    public Task Consume(ConsumeContext<ProductSalesChanged> context) =>
        _products.ApplySalesAsync(context.Message.Items.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.QuantityDelta)));
}

/// <summary>Đánh giá thêm / ẩn / hiện ở Core → điểm trung bình (hàng đợi <c>catalog-product-rating-adjusted</c>).</summary>
public class ProductRatingAdjustedConsumer : IConsumer<ProductRatingAdjusted>
{
    private readonly IProductService _products;
    public ProductRatingAdjustedConsumer(IProductService products) => _products = products;
    public Task Consume(ConsumeContext<ProductRatingAdjusted> context) =>
        _products.ApplyRatingAsync(context.Message.ProductId, context.Message.Rating, context.Message.CountDelta);
}
