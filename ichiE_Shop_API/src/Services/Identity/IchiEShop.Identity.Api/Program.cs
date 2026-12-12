using IchiEShop.Identity.Api.Auth;
using IchiEShop.Identity.Infrastructure;
using IchiEShop.Identity.Infrastructure.Avatars;
using IchiEShop.Identity.Infrastructure.Persistence;
using IchiEShop.Identity.Infrastructure.Security;
using IchiEShop.ServiceDefaults;
using Serilog;

// Identity service: tài khoản, đăng nhập, phát JWT (RS256), quên/đặt lại mật khẩu, quản lý tài khoản (admin).
// CSDL riêng IchiE_Identity. Mọi thay đổi tài khoản phát sự kiện UserAccountChanged qua RabbitMQ (outbox).
// Đứng sau Gateway: /api/auth/**, /api/users/** — xem docs/kien-truc-microservice.md.

if (args.Contains("--generate-signing-key"))
{
    // In ra một khóa riêng RSA mới (base64 PKCS#8) để đặt vào user-secrets / biến môi trường Jwt__SigningKey.
    Console.WriteLine(JwtSigningKey.Generate());
    return;
}

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.UseIchiESerilog("identity", "identity");
    builder.AddIchiEForwardedHeaders();

    builder.Services.AddIchiEApiControllers();
    builder.Services.AddHealthChecks();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(o => o.SwaggerDoc("v1", new() { Title = "ichiE Shop — Identity service", Version = "v1" }));

    // Khóa ký nạp ngay lúc khởi động: thiếu / sai / yếu thì dừng luôn, không chạy với khóa đoán được.
    var signingKey = new JwtSigningKey(builder.Configuration);
    builder.Services.AddSingleton(signingKey);
    builder.Services.AddIdentityServiceInfrastructure(builder.Configuration);
    builder.Services.AddIchiEJwtAuthentication(builder.Configuration, SessionValidator.ValidateAsync, signingKey.Key);
    builder.Services.AddAuthorization();

    var app = builder.Build();
    app.UseForwardedHeaders();
    app.UseCorrelationId();
    app.UseIchiEInstanceHeader();   // X-Instance khi chạy nhiều bản (Docker) — demo chia tải
    app.UseIchiESecurityHeaders();

    // Ảnh đại diện (Gateway chuyển /uploads/avatars/** về đây). Chỉ phục vụ đúng thư mục này, không phải cả wwwroot.
    var avatarDir = LocalAvatarStore.DirectoryOf(app.Environment);
    Directory.CreateDirectory(avatarDir);
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(avatarDir),
        RequestPath = LocalAvatarStore.RequestPath
    });
    app.UseSerilogRequestLogging();

    await IdentitySeeder.SeedAsync(app.Services);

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
    Log.Fatal(ex, "Identity service terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
