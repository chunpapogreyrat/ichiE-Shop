using System.Text;
using System.Text.Encodings.Web;
using IchiEShop.Application.Common;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Infrastructure.Seed;
using IchiEShop.ServiceDefaults;
using IchiEShop.Services.Extensions;
using IchiEShop.WebApi.Auth;
using IchiEShop.WebApi.Filters;
using IchiEShop.WebApi.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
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

    builder.Services.AddControllers(options =>
    {
        options.Filters.Add<ApiResponseWrapperFilter>();
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });

    builder.Services.Configure<ApiBehaviorOptions>(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(e => e.Key, e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray());
            return new BadRequestObjectResult(ApiResponse<object>.Fail("Dữ liệu không hợp lệ.", errors));
        };
    });

    var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("ichiE", policy =>
            policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod());
    });

    var jwt = builder.Configuration.GetSection("Jwt");
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            // IssuerSigningKey đặt bên dưới, đọc khóa từ cấu hình cuối cùng (user-secrets / biến môi trường), không đọc sớm.
        };
        // Sprint C3: kiểm tài khoản còn tồn tại, chưa bị khóa, security stamp còn khớp (vá R6, R13).
        options.Events = new JwtBearerEvents { OnTokenValidated = SessionValidator.ValidateAsync };
    });
    builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
        .Configure<IConfiguration>((options, config) =>
            options.TokenValidationParameters.IssuerSigningKey =
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey.Require(config))));
    builder.Services.AddAuthorization();
    builder.Services.AddScoped<ITokenService, JwtTokenService>();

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
    JwtKey.Require(app.Configuration);   // fail-fast: thiếu/yếu khóa JWT thì không khởi động

    // Sprint B4: ảnh sản phẩm/bài viết/ký gửi do người dùng tải lên được lưu và phục vụ tĩnh ngay tại API
    // (WebMvc chạy khác origin :5200 nên không dùng chung wwwroot được) — xem LocalFileStorage.
    Directory.CreateDirectory(Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "uploads"));
    // Header bảo mật (nosniff quan trọng nhất ở đây: ảnh người dùng tải lên được phục vụ tĩnh từ API)
    app.UseIchiESecurityHeaders();
    app.UseStaticFiles();

    app.UseSerilogRequestLogging();

    await DbInitializer.SeedAsync(app.Services);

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
    app.MapHealthChecks("/health");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
