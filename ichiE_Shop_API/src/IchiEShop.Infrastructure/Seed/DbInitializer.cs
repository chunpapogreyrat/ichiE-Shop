using Microsoft.Extensions.Logging;
using IchiEShop.Messaging;
using IchiEShop.UserDirectory;
using System.Data.Common;
using System.Text.RegularExpressions;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Persistence;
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

        await db.Database.MigrateWithRetryAsync("core", sp.GetService<ILoggerFactory>()?.CreateLogger(typeof(DbInitializer)));

        // 1–2. Vai trò + tài khoản mẫu do Identity service tạo (microservice G2). Ở đây chỉ thêm BẢN SAO của 2 tài khoản
        // mẫu (Id cố định khớp seed-catalog.sql) để dashboard / đánh giá có tên ngay cả trước khi sự kiện từ Identity tới.
        // Dấu bảo mật để trống: token thật đầu tiên của tài khoản sẽ cập nhật (xem UserDirectoryService).
        await EnsureDirectoryEntryAsync(db, "admin-user", "admin", "admin@ichie.vn", "Admin ichiE", "Admin");
        await EnsureDirectoryEntryAsync(db, "demo-user", "khach", "khach@ichie.vn", "Nguyễn Văn Khách", "Customer");

        // 3. Nội dung mẫu (chỉ khi CSDL mới — chưa có bản sao sản phẩm nào). Script vẫn ghi vào các bảng danh mục cũ (giữ lại
        // từ trước G4) rồi đổ sang bản sao; Catalog service tự nạp bản gốc cùng Id và phát sự kiện ghi đè sau đó.
        if (!await db.CatalogProducts.IgnoreQueryFilters().AnyAsync())
        {
            await RunSeedScriptAsync(db);
            await db.Database.ExecuteSqlRawAsync(CatalogReplicaFill.Sql);
        }

        // 4. Trang tĩnh mẫu (chính sách, hướng dẫn) — chạy cả với DB đã có dữ liệu trước khi có bảng này.
        if (!await db.StaticPages.AnyAsync())
        {
            db.StaticPages.AddRange(StaticPageDefaults.All(DateTime.UtcNow));
            await db.SaveChangesAsync();
        }
        else await RefreshSamplePagesAsync(db);
    }

    /// <summary>
    /// Câu chữ mẫu đổi theo chức năng mới (vd chính sách bảo mật thêm mục trợ lý AI) → cập nhật các trang chưa ai sửa tay.
    /// Trang admin đã lưu lại thì giữ nguyên.
    /// </summary>
    private static async Task RefreshSamplePagesAsync(IchiEShopDbContext db)
    {
        var samples = StaticPageDefaults.All(DateTime.UtcNow).ToDictionary(p => p.Slug);
        var untouched = await db.StaticPages.Where(p => p.UpdatedBy == StaticPageDefaults.SampleAuthor).ToListAsync();
        foreach (var page in untouched)
        {
            if (!samples.TryGetValue(page.Slug, out var sample) || page.Content == sample.Content) continue;
            page.Content = sample.Content;
            page.UpdatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
    }

    private static async Task EnsureDirectoryEntryAsync(IchiEShopDbContext db,
        string id, string userName, string email, string fullName, string role)
    {
        if (await db.UserAccounts.AnyAsync(u => u.Id == id)) return;
        db.UserAccounts.Add(new UserAccount
        {
            Id = id,
            UserName = userName,
            Email = email,
            FullName = fullName,
            Role = role,
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.MinValue   // sự kiện thật từ Identity luôn ghi đè
        });
        await db.SaveChangesAsync();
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
