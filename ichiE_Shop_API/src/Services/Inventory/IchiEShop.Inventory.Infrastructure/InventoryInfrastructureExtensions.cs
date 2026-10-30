using Microsoft.Extensions.Logging;
using System.Data.Common;
using IchiEShop.Inventory.Application.Interfaces;
using IchiEShop.Inventory.Application.Services;
using IchiEShop.Inventory.Infrastructure.Messaging;
using IchiEShop.Inventory.Infrastructure.Persistence;
using IchiEShop.Messaging;
using IchiEShop.UserDirectory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Inventory.Infrastructure;

public static class InventoryInfrastructureExtensions
{
    public static IServiceCollection AddInventoryInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<InventoryDbContext>(o => o.UseSqlServer(config.GetConnectionString("InventoryDb")));
        services.AddScoped<IInventoryDbContext>(sp => sp.GetRequiredService<InventoryDbContext>());
        services.AddScoped<IStockNotifier, StockNotifier>();
        services.AddScoped<StockService>();
        services.AddScoped<SupplierService>();
        services.AddScoped<ReservationService>();
        services.AddScoped<CatalogSyncService>();
        services.AddUserDirectory<InventoryDbContext>();

        services.AddIchiEMessaging<InventoryDbContext>(config, "inventory", x =>
        {
            x.AddConsumer<OrderPlacedConsumer>();
            x.AddConsumer<OrderCancelledConsumer>();
            x.AddConsumer<ProductCatalogChangedConsumer>();
            x.AddUserDirectoryConsumer();
        });
        return services;
    }

    /// <summary>Lần chạy đầu: áp migration; bảng nhà cung cấp trống thì nạp 4 nhà cung cấp mẫu (cùng Id với dữ liệu cũ).</summary>
    public static async Task SeedInventoryAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        await db.Database.MigrateWithRetryAsync("inventory", scope.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger("Inventory.Startup"));
        if (await db.Suppliers.AnyAsync()) return;

        var assembly = typeof(InventoryDbContext).Assembly;
        var name = Array.Find(assembly.GetManifestResourceNames(), n => n.EndsWith("seed-suppliers.sql", StringComparison.OrdinalIgnoreCase));
        if (name is null) return;
        await using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        var sql = await reader.ReadToEndAsync();
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        try
        {
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            await connection.CloseAsync();
        }
    }
}
