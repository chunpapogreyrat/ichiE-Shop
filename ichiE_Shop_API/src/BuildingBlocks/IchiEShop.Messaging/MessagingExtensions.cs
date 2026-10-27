using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Messaging;

public static class MessagingExtensions
{
    /// <summary>
    /// MassTransit trên RabbitMQ cho một service, kèm <b>Transactional Outbox</b> trên CSDL của service đó:
    /// <list type="bullet">
    /// <item><b>Gửi:</b> <c>IPublishEndpoint.Publish</c> không gửi thẳng lên RabbitMQ mà ghi vào bảng <c>OutboxMessage</c>
    /// cùng giao dịch với dữ liệu nghiệp vụ; một tiến trình nền đẩy lên RabbitMQ sau khi giao dịch commit. Dữ liệu đã lưu thì
    /// sự kiện chắc chắn được gửi (kể cả khi RabbitMQ đang tắt — gửi bù khi chạy lại); giao dịch rollback thì không có sự kiện.</item>
    /// <item><b>Nhận:</b> bảng <c>InboxState</c> ghi lại sự kiện đã xử lý → RabbitMQ giao lặp cũng chỉ xử lý một lần.
    /// Lỗi tạm thời được thử lại 4 lần (0,1s → 5s) trước khi vào hàng đợi lỗi <c>*_error</c>.</item>
    /// </list>
    /// Hàng đợi đặt tên theo service (vd <c>core-user-account-changed</c>) nên mỗi service nhận một bản của sự kiện.
    /// Cấu hình: mục <c>RabbitMq</c> (Host, VirtualHost, Username, Password); mật khẩu đặt bằng user-secrets/biến môi trường.
    /// DbContext phải gọi <c>modelBuilder.AddIchiEMessagingTables()</c>.
    /// </summary>
    public static IServiceCollection AddIchiEMessaging<TDbContext>(this IServiceCollection services, IConfiguration config,
        string serviceName, Action<IBusRegistrationConfigurator>? addConsumers = null)
        where TDbContext : DbContext
    {
        services.AddMassTransit(x =>
        {
            x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(serviceName, false));
            addConsumers?.Invoke(x);

            x.AddEntityFrameworkOutbox<TDbContext>(o =>
            {
                o.UseSqlServer();
                o.UseBusOutbox();
                o.QueryDelay = TimeSpan.FromSeconds(1);
                // Mặc định RepeatableRead: nhiều consumer cùng ĐỌC rồi GHI một dòng (vd 6 đơn tranh món cuối) giữ khóa đọc tới
                // cuối giao dịch → khóa chết lẫn nhau, thử lại vẫn khóa chết. ReadCommitted + khóa lạc quan (RowVersion) của
                // entity: một bên ghi được, các bên kia lỗi xung đột → thử lại với dữ liệu mới. Inbox vẫn khóa bằng UPDLOCK.
                o.IsolationLevel = System.Data.IsolationLevel.ReadCommitted;
            });

            x.AddConfigureEndpointsCallback((context, _, endpoint) =>
            {
                endpoint.UseMessageRetry(r => r.Intervals(100, 500, 1000, 5000));
                endpoint.UseEntityFrameworkOutbox<TDbContext>(context);
            });

            x.UsingRabbitMq((context, cfg) =>
            {
                var mq = config.GetSection("RabbitMq");
                cfg.Host(mq["Host"] ?? "localhost", mq["VirtualHost"] ?? "/", h =>
                {
                    h.Username(mq["Username"] is { Length: > 0 } user ? user : "guest");
                    h.Password(mq["Password"] is { Length: > 0 } pass ? pass : "guest");
                });
                cfg.ConfigureEndpoints(context);
            });
        });
        return services;
    }

    /// <summary>Bảng của Transactional Outbox/Inbox (OutboxMessage, OutboxState, InboxState) trong CSDL của service.</summary>
    public static ModelBuilder AddIchiEMessagingTables(this ModelBuilder modelBuilder)
    {
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
        return modelBuilder;
    }
}
