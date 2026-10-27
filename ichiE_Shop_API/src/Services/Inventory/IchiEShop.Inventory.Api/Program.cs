using IchiEShop.Inventory.Infrastructure;
using IchiEShop.ServiceDefaults;
using IchiEShop.UserDirectory;
using Serilog;

// Inventory service (microservice G3): tồn kho, nhập/điều chỉnh, nhà cung cấp, và bước "giữ hàng" của saga đặt hàng.
// CSDL riêng IchiE_Inventory. Nhận OrderPlaced / OrderCancelled / ProductCatalogChanged, phát StockReserved /
// StockReservationFailed / ProductStockChanged qua RabbitMQ (outbox). Đứng sau Gateway: /api/inventory/**, /api/suppliers/**.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.UseIchiESerilog("inventory", "inventory");
    builder.AddIchiEForwardedHeaders();

    builder.Services.AddIchiEApiControllers();
    builder.Services.AddHealthChecks();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(o => o.SwaggerDoc("v1", new() { Title = "ichiE Shop — Inventory service", Version = "v1" }));

    builder.Services.AddInventoryInfrastructure(builder.Configuration);
    // JWT do Identity phát (khóa công khai qua JWKS); kiểm khóa / dấu bảo mật trên bản sao tài khoản của chính Inventory.
    builder.Services.AddIchiEJwtAuthentication(builder.Configuration, SessionValidator.ValidateAsync);
    builder.Services.AddAuthorization();

    var app = builder.Build();
    app.UseForwardedHeaders();
    app.UseCorrelationId();
    app.UseIchiEInstanceHeader();   // X-Instance khi chạy nhiều bản (Docker) — demo chia tải
    app.UseIchiESecurityHeaders();
    app.UseSerilogRequestLogging();

    await app.Services.SeedInventoryAsync();

    app.UseMiddleware<GlobalExceptionMiddleware>();
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }
    else
    {
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapIchiEHealthChecks();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Inventory service terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
