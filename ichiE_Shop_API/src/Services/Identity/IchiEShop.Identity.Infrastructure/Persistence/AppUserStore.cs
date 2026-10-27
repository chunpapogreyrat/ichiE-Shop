using IchiEShop.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace IchiEShop.Identity.Infrastructure.Persistence;

/// <summary>
/// Store của ASP.NET Identity, thêm một việc: mỗi lần Identity đổi dấu bảo mật (tạo tài khoản, đổi/đặt lại mật khẩu,
/// <c>UpdateSecurityStampAsync</c>…) thì ghi lại thời điểm vào <see cref="AppUser.SecurityStampChangedAt"/> —
/// mọi đường đổi dấu đều đi qua hàm này nên không sót trường hợp nào.
/// </summary>
public class AppUserStore : UserStore<AppUser, IdentityRole, IdentityServiceDbContext>
{
    public AppUserStore(IdentityServiceDbContext context, IdentityErrorDescriber? describer = null) : base(context, describer) { }

    public override Task SetSecurityStampAsync(AppUser user, string stamp, CancellationToken cancellationToken = default)
    {
        user.SecurityStampChangedAt = DateTime.UtcNow;
        return base.SetSecurityStampAsync(user, stamp, cancellationToken);
    }
}
