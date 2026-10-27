using IchiEShop.Contracts.Identity;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Domain;
using MassTransit;
using Microsoft.AspNetCore.Identity;

namespace IchiEShop.Identity.Infrastructure.Persistence;

/// <summary>
/// Giao dịch thay đổi tài khoản + sự kiện (Transactional Outbox). UserManager tự gọi SaveChanges sau mỗi thao tác, nên
/// mở một giao dịch CSDL bao ngoài: thay đổi tài khoản → ghi <see cref="UserAccountChanged"/> vào bảng OutboxMessage →
/// commit một lần. MassTransit đẩy sự kiện lên RabbitMQ sau khi commit (RabbitMQ tắt thì đẩy bù khi bật lại).
/// </summary>
public class AccountTransaction : IAccountTransaction
{
    private readonly IdentityServiceDbContext _db;
    private readonly UserManager<AppUser> _users;
    private readonly IPublishEndpoint _publish;

    public AccountTransaction(IdentityServiceDbContext db, UserManager<AppUser> users, IPublishEndpoint publish)
    {
        _db = db;
        _users = users;
        _publish = publish;
    }

    public async Task RunAsync(Func<Task<AppUser>> change)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        var user = await change();
        await _publish.Publish(await ToEventAsync(user));
        await _db.SaveChangesAsync();   // lưu bản ghi outbox
        await tx.CommitAsync();
    }

    private async Task<UserAccountChanged> ToEventAsync(AppUser user) => new()
    {
        UserId = user.Id,
        UserName = user.UserName ?? string.Empty,
        Email = user.Email,
        FullName = user.FullName,
        Phone = user.PhoneNumber,
        Role = (await _users.GetRolesAsync(user)).FirstOrDefault() ?? AccountRoles.Customer,
        Status = user.Status,
        SecurityStamp = user.SecurityStamp ?? string.Empty,
        SecurityStampChangedAt = user.SecurityStampChangedAt,
        CreatedAt = user.CreatedAt,
        ChangedAt = DateTime.UtcNow
    };
}
