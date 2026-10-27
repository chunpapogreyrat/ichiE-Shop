using IchiEShop.Contracts.Identity;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.UserDirectory;

/// <summary>
/// Bản sao tài khoản ở một service (microservice G2 — Core; G3 — thêm Inventory), lưu trong CSDL của chính service đó. Hai nguồn cập nhật:
/// <list type="number">
/// <item><b>Sự kiện</b> <c>UserAccountChanged</c> từ Identity (qua RabbitMQ) — nguồn chính, mang đủ trạng thái.</item>
/// <item><b>Token</b> của request — chỉ để lấp chỗ trống khi sự kiện chưa tới: tài khoản mới đăng ký gọi Core ngay sau
/// khi đăng nhập, hoặc vừa đổi mật khẩu nhận token mới mà sự kiện còn trên đường đi.</item>
/// </list>
/// Phân biệt token cũ (bị thu hồi) với token mới (bản sao chưa biết) bằng thời điểm: token phát SAU lần đổi dấu bảo mật
/// cuối cùng mà service biết thì là token mới → nhận và cập nhật; phát TRƯỚC thì là token đã bị thu hồi → từ chối.
/// </summary>
public class UserDirectoryService<TDbContext> : IUserDirectoryService where TDbContext : DbContext
{
    private readonly TDbContext _db;

    public UserDirectoryService(TDbContext db) => _db = db;

    private DbSet<UserAccount> Accounts => _db.Set<UserAccount>();

    public async Task<string?> ValidateSessionAsync(SessionIdentity identity)
    {
        var account = await Accounts.FirstOrDefaultAsync(u => u.Id == identity.UserId);
        if (account is null)
        {
            await AddFromTokenAsync(identity);
            return null;
        }

        if (account.Status == "Locked")
            return "Tài khoản đã bị khóa.";

        if (string.Equals(account.SecurityStamp, identity.SecurityStamp, StringComparison.Ordinal))
            return null;

        // iat của JWT tính bằng giây (làm tròn xuống) → so với mốc đổi dấu cũng làm tròn xuống giây.
        if (identity.IssuedAt > TruncateToSeconds(account.SecurityStampChangedAt))
        {
            account.SecurityStamp = identity.SecurityStamp;
            account.SecurityStampChangedAt = identity.IssuedAt;
            await _db.SaveChangesAsync();
            return null;
        }
        return "Phiên đăng nhập không còn hiệu lực (mật khẩu hoặc vai trò đã thay đổi).";
    }

    public async Task ApplyAsync(UserAccountChanged change)
    {
        var account = await Accounts.FirstOrDefaultAsync(u => u.Id == change.UserId);
        if (account is null)
        {
            account = new UserAccount { Id = change.UserId };
            Accounts.Add(account);
        }
        else if (change.ChangedAt < account.UpdatedAt)
        {
            return;   // sự kiện cũ đến trễ / giao lặp
        }

        account.UserName = change.UserName;
        account.Email = change.Email;
        account.FullName = change.FullName;
        account.Phone = change.Phone;
        account.Role = change.Role;
        account.Status = change.Status;
        account.CreatedAt = change.CreatedAt;
        account.UpdatedAt = change.ChangedAt;
        // Dấu bảo mật: giữ bản mới hơn — có thể service đã biết dấu mới hơn từ token trước khi sự kiện này tới.
        if (change.SecurityStampChangedAt >= account.SecurityStampChangedAt)
        {
            account.SecurityStamp = change.SecurityStamp;
            account.SecurityStampChangedAt = change.SecurityStampChangedAt;
        }
        await _db.SaveChangesAsync();
    }

    private async Task AddFromTokenAsync(SessionIdentity identity)
    {
        var account = new UserAccount
        {
            Id = identity.UserId,
            UserName = identity.UserName,
            Email = identity.Email,
            FullName = identity.FullName,
            Role = identity.Role,
            Status = "Active",
            SecurityStamp = identity.SecurityStamp,
            SecurityStampChangedAt = identity.IssuedAt,
            CreatedAt = identity.IssuedAt,
            UpdatedAt = DateTime.MinValue   // sự kiện thật từ Identity (dù đến sau) luôn ghi đè
        };
        Accounts.Add(account);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Request song song (hoặc sự kiện) vừa thêm cùng tài khoản — bỏ bản của mình, không để lại trong DbContext
            // (nếu không, lần SaveChanges kế tiếp của request này sẽ thử thêm lại và lỗi).
            _db.Entry(account).State = EntityState.Detached;
        }
    }

    private static DateTime TruncateToSeconds(DateTime value) => value.AddTicks(-(value.Ticks % TimeSpan.TicksPerSecond));
}
