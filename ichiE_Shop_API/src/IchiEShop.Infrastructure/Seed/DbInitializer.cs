using System.Data.Common;
using System.Text.RegularExpressions;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Infrastructure.Seed;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<IchiEShopDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        // 1. Roles
        var roles = new[] { "Admin", "Staff", "Warehouse", "Customer" };
        foreach (var name in roles)
        {
            if (!await roleManager.RoleExistsAsync(name))
                await roleManager.CreateAsync(new IdentityRole(name) { Id = $"role-{name.ToLower()}" });
        }

        // 2. Accounts (Id cố định để khớp FK trong seed-catalog.sql)
        await EnsureUserAsync(userManager, "admin-user", "admin", "admin@ichie.vn", "Admin ichiE", "Admin@123", "Admin");
        await EnsureUserAsync(userManager, "demo-user", "khach", "khach@ichie.vn", "Nguyễn Văn Khách", "Khach@123", "Customer");

        // 3. Catalog + content (chỉ khi chưa có sản phẩm)
        if (!await db.Products.AnyAsync())
            await RunSeedScriptAsync(db);

        // 4. Trang tĩnh mẫu (chính sách, hướng dẫn) — chạy cả với DB đã có dữ liệu trước khi có bảng này.
        if (!await db.StaticPages.AnyAsync())
        {
            db.StaticPages.AddRange(StaticPageDefaults.All(DateTime.UtcNow));
            await db.SaveChangesAsync();
        }
    }

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> userManager,
        string id, string userName, string email, string fullName, string password, string role)
    {
        if (await userManager.FindByNameAsync(userName) is not null) return;

        var user = new ApplicationUser
        {
            Id = id,
            UserName = userName,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            Status = "Active",
            CreatedAt = DateTime.UtcNow
        };
        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(user, role);
    }

    private static async Task RunSeedScriptAsync(IchiEShopDbContext db)
    {
        var assembly = typeof(DbInitializer).Assembly;
        var resourceName = Array.Find(assembly.GetManifestResourceNames(),
            n => n.EndsWith("seed-catalog.sql", StringComparison.OrdinalIgnoreCase));
        if (resourceName is null) return;

        await using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        var script = await reader.ReadToEndAsync();

        var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        try
        {
            foreach (var batch in batches)
            {
                var sql = batch.Trim();
                if (sql.Length == 0) continue;
                await using DbCommand command = connection.CreateCommand();
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            await connection.CloseAsync();
        }
    }
}
