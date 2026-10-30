using Microsoft.Extensions.Logging;
using IchiEShop.Messaging;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Identity.Infrastructure.Persistence;

/// <summary>
/// Lần chạy đầu: áp migration, tạo 4 vai trò và 2 tài khoản mẫu (README). Id cố định "admin-user" / "demo-user" — khớp dữ
/// liệu mẫu của Core (đơn, địa chỉ, đánh giá trong seed-catalog.sql). Tạo qua <see cref="IAccountTransaction"/> nên Core
/// nhận sự kiện và có bản sao tài khoản như mọi tài khoản khác.
/// CSDL đã có tài khoản (vd đã chép từ CSDL cũ bằng scripts/microservice/migrate-identity.sql) thì không tạo thêm.
/// </summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<IdentityServiceDbContext>();
        await db.Database.MigrateWithRetryAsync("identity", sp.GetService<ILoggerFactory>()?.CreateLogger(typeof(IdentitySeeder)));

        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var name in AccountRoles.All)
            if (!await roles.RoleExistsAsync(name))
                await roles.CreateAsync(new IdentityRole(name) { Id = $"role-{name.ToLowerInvariant()}" });

        var users = sp.GetRequiredService<UserManager<AppUser>>();
        var accounts = sp.GetRequiredService<IAccountTransaction>();
        await EnsureUserAsync(users, accounts, "admin-user", "admin", "admin@ichie.vn", "Admin ichiE", "Admin@123", AccountRoles.Admin);
        await EnsureUserAsync(users, accounts, "demo-user", "khach", "khach@ichie.vn", "Nguyễn Văn Khách", "Khach@123", AccountRoles.Customer);
    }

    private static async Task EnsureUserAsync(UserManager<AppUser> users, IAccountTransaction accounts,
        string id, string userName, string email, string fullName, string password, string role)
    {
        if (await users.FindByNameAsync(userName) is not null) return;
        await accounts.RunAsync(async () =>
        {
            var user = new AppUser
            {
                Id = id,
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                Status = AccountStatuses.Active,
                CreatedAt = DateTime.UtcNow
            };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Không tạo được tài khoản mẫu '{userName}': " +
                                                    string.Join(" ", result.Errors.Select(e => e.Description)));
            await users.AddToRoleAsync(user, role);
            return user;
        });
    }
}
