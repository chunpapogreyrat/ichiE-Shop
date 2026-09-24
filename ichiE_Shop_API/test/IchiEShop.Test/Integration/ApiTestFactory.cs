using IchiEShop.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace IchiEShop.Test.Integration;

public class ApiTestFactory : WebApplicationFactory<Program>
{
    public const string TestConn =
        "Server=localhost;Database=IchiEShopDb_IntegrationTest;Trusted_Connection=True;" +
        "TrustServerCertificate=True;MultipleActiveResultSets=True";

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
