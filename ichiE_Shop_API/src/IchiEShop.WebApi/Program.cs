using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Infrastructure.Seed;
using IchiEShop.ServiceDefaults;
using IchiEShop.Services.Extensions;
using IchiEShop.UserDirectory;
using Microsoft.OpenApi;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Core service (phần lõi còn lại sau khi tách microservice) — log logs/ichie-*.log, mỗi dòng có mã tương quan.
    builder.UseIchiESerilog("core", "ichie");

    // Controller trả phong bì ApiResponse, lỗi kiểm dữ liệu → 400 có danh sách lỗi (ServiceDefaults, dùng chung các service).
    builder.Services.AddIchiEApiControllers();

    var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("ichiE", policy =>
            policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod());
    });

    // JWT do Identity service phát (RS256) — Core chỉ giữ khóa CÔNG KHAI, tải qua Jwt:MetadataAddress (JWKS của Identity),
    // không tự phát được token. Sprint C3: SessionValidator kiểm tài khoản khóa / dấu bảo mật trên bản sao UserDirectory.
    builder.Services.AddIchiEJwtAuthentication(builder.Configuration, SessionValidator.ValidateAsync);
    builder.Services.AddAuthorization();

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "ichiE Shop API",
            Version = "v1",
            Description = "Web API cho he thong ichiE Shop"
        });

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Nhập JWT token (chỉ phần token, KHÔNG kèm 'Bearer ')."
        });

        options.AddSecurityRequirement(_ => new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecuritySchemeReference("Bearer"),
                new List<string>()
            }
        });
    });

    builder.Services.AddIchiEShopInfrastructure(builder.Configuration);
    builder.Services.AddIchiEShopServices();

    // Sau Cloudflare (ReverseProxy:Mode = Cloudflare): IP khách thật lấy từ CF-Connecting-IP — xem ServiceDefaults.
    builder.AddIchiEForwardedHeaders();
    builder.Services.AddHealthChecks();

    var app = builder.Build();
    app.UseForwardedHeaders();   // đầu pipeline: log + HTTPS redirect thấy IP/giao thức thật khi chạy sau Cloudflare
    app.UseCorrelationId();      // cùng mã X-Correlation-Id với Gateway/MVC → tra log cả chuỗi xử lý

    // Sprint B4: ảnh sản phẩm/bài viết/ký gửi do người dùng tải lên được lưu và phục vụ tĩnh ngay tại API
    // (WebMvc chạy khác origin :5200 nên không dùng chung wwwroot được) — xem LocalFileStorage.
    Directory.CreateDirectory(Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "uploads"));
    // Header bảo mật (nosniff quan trọng nhất ở đây: ảnh người dùng tải lên được phục vụ tĩnh từ API)
    app.UseIchiESecurityHeaders();
    app.UseStaticFiles();

    app.UseSerilogRequestLogging();

    if (await DbInitializer.SeedAsync(app.Services))
    {
        // CSDL mới vừa nạp danh mục mẫu: báo Inventory service toàn bộ sản phẩm + tồn ban đầu (microservice G3).
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IProductService>().PublishCatalogSnapshotAsync();
    }

    app.UseMiddleware<GlobalExceptionMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "ichiE Shop API v1");
            options.RoutePrefix = "swagger";
        });
    }
    else
    {
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseCors("ichiE");
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapIchiEHealthChecks();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
