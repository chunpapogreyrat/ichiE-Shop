using System.Data;
using Microsoft.Extensions.Logging;
using System.Data.Common;
using System.Text.RegularExpressions;
using IchiEShop.Catalog.Application.Interfaces;
using IchiEShop.Catalog.Application.Services;
using IchiEShop.Catalog.Infrastructure.Messaging;
using IchiEShop.Catalog.Infrastructure.Persistence;
using IchiEShop.Catalog.Infrastructure.Storage;
using IchiEShop.Messaging;
using IchiEShop.UserDirectory;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Catalog.Infrastructure;

public static class CatalogInfrastructureExtensions
{
    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<CatalogDbContext>(o => o.UseSqlServer(config.GetConnectionString("CatalogDb"),
            // Nạp nhiều collection (Images + Variants) bằng nhiều câu SELECT thay vì một JOIN nhân bản dòng (như Core).
            sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IIntegrationEvents, OutboxIntegrationEvents>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<ISeriesService, SeriesService>();
        services.AddUserDirectory<CatalogDbContext>();

        services.AddIchiEMessaging<CatalogDbContext>(config, "catalog", x =>
        {
            x.AddConsumer<ProductStockChangedConsumer>();
            x.AddConsumer<ProductSalesChangedConsumer>();
            x.AddConsumer<ProductRatingAdjustedConsumer>();
            x.AddUserDirectoryConsumer();
        });
        return services;
    }

    /// <summary>
    /// Lần chạy đầu: áp migration; danh mục trống thì nạp dữ liệu mẫu (seed-catalog-products.sql — cùng Id với Core) rồi phát
    /// toàn bộ danh mục cho Inventory / Core (ProductCatalogChanged, CategoryCatalogChanged) qua outbox.
    /// </summary>
    public static async Task SeedCatalogAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<CatalogDbContext>();
        // Chạy nhiều bản cùng lúc (docker compose --scale catalog=3) trên CSDL trống: chỉ một bản được tạo CSDL + nạp mẫu,
        // các bản kia chờ rồi thấy đã có sản phẩm → bỏ qua (không nạp trùng, không phát sự kiện trùng).
        await using var seedLock = await AcquireSeedLockAsync(db.Database.GetConnectionString());
        await db.Database.MigrateWithRetryAsync("catalog", sp.GetService<ILoggerFactory>()?.CreateLogger("Catalog.Startup"));
        if (await db.Products.IgnoreQueryFilters().AnyAsync()) return;

        await RunSeedScriptAsync(db);
        var events = sp.GetRequiredService<IIntegrationEvents>();
        foreach (var c in await db.Categories.AsNoTracking().ToListAsync())
            await events.PublishAsync(CatalogEvents.From(c));
        await db.SaveChangesAsync();
        await sp.GetRequiredService<IProductService>().PublishCatalogSnapshotAsync();
    }

    private const string SeedLockName = "ichie-catalog-seed";

    /// <summary>
    /// Khóa ứng dụng SQL Server (<c>sp_getapplock</c>, phạm vi phiên) đặt trên CSDL <c>master</c> — có được cả khi CSDL Catalog
    /// chưa tồn tại. Tiến trình chết thì SQL Server tự nhả khóa. Kết nối riêng, không pool, không MARS.
    /// </summary>
    private static async Task<SeedLock> AcquireSeedLockAsync(string? connectionString)
    {
        var master = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "master", Pooling = false, MultipleActiveResultSets = false,
        }.ConnectionString;
        var conn = new SqlConnection(master);
        try
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"DECLARE @r int; EXEC @r = sp_getapplock @Resource = N'{SeedLockName}', @LockMode = N'Exclusive', " +
                              "@LockOwner = N'Session', @LockTimeout = 120000; SELECT @r;";
            cmd.CommandTimeout = 130;
            var result = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            return result >= 0
                ? new SeedLock(conn)
                : throw new InvalidOperationException($"Không lấy được khóa nạp dữ liệu Catalog (sp_getapplock = {result}).");
        }
        catch
        {
            await conn.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Nhả khóa bằng lệnh rồi mới đóng kết nối. Chỉ đóng kết nối là chưa đủ: đo tải 13/12/2026 gặp phiên SQL vẫn "sleeping" và
    /// giữ khóa nhiều phút sau khi kết nối TCP đã mất, mọi bản Catalog bật sau đó chờ hết 120 giây rồi chết.
    /// </summary>
    private sealed class SeedLock(SqlConnection conn) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await using (conn)
            {
                // Kết nối đứt giữa chừng thì không còn gì để nhả; lỗi ở đây không được che lỗi thật lúc nạp dữ liệu.
                if (conn.State != ConnectionState.Open) return;
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = $"EXEC sp_releaseapplock @Resource = N'{SeedLockName}', @LockOwner = N'Session';";
                try { await cmd.ExecuteNonQueryAsync(); }
                catch (SqlException) { }
            }
        }
    }

    private static async Task RunSeedScriptAsync(CatalogDbContext db)
    {
        var assembly = typeof(CatalogDbContext).Assembly;
        var name = Array.Find(assembly.GetManifestResourceNames(), n => n.EndsWith("seed-catalog-products.sql", StringComparison.OrdinalIgnoreCase));
        if (name is null) return;
        await using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        var script = await reader.ReadToEndAsync();
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        try
        {
            foreach (var batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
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
