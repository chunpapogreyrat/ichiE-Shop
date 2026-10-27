using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Contracts.Identity;
using MassTransit;

namespace IchiEShop.Services.Messaging;

/// <summary>
/// Nhận sự kiện tài khoản từ Identity service (hàng đợi <c>core-user-account-changed</c>) và cập nhật bản sao UserDirectory.
/// Inbox của MassTransit bảo đảm mỗi sự kiện chỉ được xử lý một lần dù RabbitMQ giao lặp.
/// </summary>
public class UserAccountChangedConsumer : IConsumer<UserAccountChanged>
{
    private readonly IUserDirectoryService _directory;

    public UserAccountChangedConsumer(IUserDirectoryService directory) => _directory = directory;

    public Task Consume(ConsumeContext<UserAccountChanged> context) => _directory.ApplyAsync(context.Message);
}
