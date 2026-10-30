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

    /// <summary>
    /// Khóa ứng dụng SQL Server (<c>sp_getapplock</c>, phạm vi phiên) đặt trên CSDL <c>master</c> — có được cả khi CSDL Catalog
    /// chưa tồn tại. Giữ tới khi đóng kết nối; tiến trình chết thì SQL Server tự nhả khóa. KHÔNG dùng pool: kết nối trả về pool
    /// thì phiên SQL vẫn sống và khóa phiên không được nhả — các bản khác chờ tới hết hạn.
    /// </summary>
    private static async Task<SqlConnection> AcquireSeedLockAsync(string? connectionString)
    {
        var master = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master", Pooling = false }.ConnectionString;
        var conn = new SqlConnection(master);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DECLARE @r int; EXEC @r = sp_getapplock @Resource = N'ichie-catalog-seed', @LockMode = N'Exclusive', " +
                          "@LockOwner = N'Session', @LockTimeout = 120000; SELECT @r;";
        cmd.CommandTimeout = 130;
        var result = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        if (result < 0)
        {
            await conn.DisposeAsync();
            throw new InvalidOperationException($"Không lấy được khóa nạp dữ liệu Catalog (sp_getapplock = {result}).");
        }
        return conn;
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
