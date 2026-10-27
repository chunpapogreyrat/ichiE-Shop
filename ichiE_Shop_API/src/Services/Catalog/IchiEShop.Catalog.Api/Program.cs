using IchiEShop.Catalog.Infrastructure;
using IchiEShop.ServiceDefaults;
using IchiEShop.UserDirectory;
using Serilog;

// Catalog service (microservice G4): sản phẩm, ảnh, biến thể, danh mục, thương hiệu, series — phần bị ĐỌC nhiều nhất của shop,
// tách riêng để chạy nhiều bản (G5: docker compose --scale catalog=3). CSDL riêng IchiE_Catalog. Phát ProductCatalogChanged /
// CategoryCatalogChanged; nhận ProductStockChanged (Inventory), ProductSalesChanged / ProductRatingAdjusted (Core).
// Đứng sau Gateway: /api/products/**, /api/categories/**, /api/brands/**, /api/series/**, /uploads/products/**.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.UseIchiESerilog("catalog", "catalog");
    builder.AddIchiEForwardedHeaders();

    builder.Services.AddIchiEApiControllers();
    builder.Services.AddHealthChecks();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(o => o.SwaggerDoc("v1", new() { Title = "ichiE Shop — Catalog service", Version = "v1" }));

    builder.Services.AddCatalogInfrastructure(builder.Configuration);
    // JWT do Identity phát (khóa công khai qua JWKS); kiểm khóa / dấu bảo mật trên bản sao tài khoản của chính Catalog.
    builder.Services.AddIchiEJwtAuthentication(builder.Configuration, SessionValidator.ValidateAsync);
    builder.Services.AddAuthorization();

    var app = builder.Build();
    app.UseForwardedHeaders();
    app.UseCorrelationId();
    app.UseIchiEInstanceHeader();   // X-Instance khi chạy nhiều bản (Docker) — demo chia tải

    // Ảnh sản phẩm do admin tải lên: lưu và phục vụ tĩnh tại Catalog (wwwroot/uploads/products/...). URL lưu trong CSDL dùng
    // địa chỉ Gateway (App:SelfUrl) — Gateway chuyển /uploads/products/** về đây.
    Directory.CreateDirectory(Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "uploads"));
    app.UseIchiESecurityHeaders();
    app.UseStaticFiles();
    app.UseSerilogRequestLogging();

    await app.Services.SeedCatalogAsync();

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
    Log.Fatal(ex, "Catalog service terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
