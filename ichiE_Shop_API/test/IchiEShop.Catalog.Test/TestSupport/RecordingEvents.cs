using IchiEShop.Catalog.Application.Interfaces;

namespace IchiEShop.Catalog.Test.TestSupport;

/// <summary>Thay outbox trong test đơn vị: giữ lại các sự kiện được phát để kiểm nội dung (không cần RabbitMQ / MassTransit).</summary>
public class RecordingEvents : IIntegrationEvents
{
    private readonly List<object> _published = new();

    public IReadOnlyList<object> Published => _published;

    public IEnumerable<T> Of<T>() => _published.OfType<T>();

    public Task PublishAsync<T>(T message) where T : class
    {
        _published.Add(message);
        return Task.CompletedTask;
    }
}
