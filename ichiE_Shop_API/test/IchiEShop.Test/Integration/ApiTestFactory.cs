using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Test.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IchiEShop.Test.Integration;

public class ApiTestFactory : WebApplicationFactory<Program>
{
    public const string TestConn =
        "Server=localhost;Database=IchiEShopDb_IntegrationTest;Trusted_Connection=True;" +
        "TrustServerCertificate=True;MultipleActiveResultSets=True";

    /// <summary>Thư hệ thống gửi ra trong lúc chạy test (thay cho FileMailSender — không ghi file vào mail-outbox).</summary>
    public CapturingMailSender Mail { get; } = new();

    /// <summary>Ảnh tải lên trong lúc chạy test (thay cho LocalFileStorage — không ghi file thật vào wwwroot/uploads).</summary>
    public FakeFileStorage Storage { get; } = new();

    public ApiTestFactory()
    {
        // Drop the test DB before the host boots — DbInitializer will Migrate+seed fresh.
        var options = new DbContextOptionsBuilder<IchiEShopDbContext>()
            .UseSqlServer(TestConn)
            .Options;
        using var ctx = new IchiEShopDbContext(options);
        ctx.Database.EnsureDeleted();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMailSender>();
            services.AddSingleton<IMailSender>(Mail);
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage>(Storage);
        });

        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:IchiEShopDb"] = TestConn,
                // Khóa JWT không còn nằm trong appsettings.json → bài test tự cấp khóa riêng (chỉ dùng cho test).
                ["Jwt:Key"] = "integration-tests-only-jwt-signing-key-0123456789abcdef"
            });
        });
    }
}
