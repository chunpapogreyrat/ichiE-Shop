using IchiEShop.Mail;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Infrastructure.Persistence;
using IchiEShop.Identity.Infrastructure.Security;
using IchiEShop.Identity.Test.TestSupport;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IchiEShop.Identity.Test.Integration;

/// <summary>
/// Identity service chạy thật trên SQL Server (CSDL test riêng, xóa trắng mỗi lần chạy) với khóa ký sinh ngẫu nhiên.
/// RabbitMQ được thay bằng bộ test của MassTransit (chạy trong bộ nhớ) — vẫn đi qua outbox thật, nên kiểm được
/// "lưu tài khoản ⇒ có sự kiện UserAccountChanged".
/// </summary>
public class IdentityTestFactory : WebApplicationFactory<Program>
{
    public const string TestConn =
        "Server=localhost;Database=IchiE_Identity_IntegrationTest;Trusted_Connection=True;" +
        "TrustServerCertificate=True;MultipleActiveResultSets=True";

    /// <summary>Khóa ký chỉ dùng cho test (sinh mới mỗi lần chạy).</summary>
    public static readonly string SigningKey = JwtSigningKey.Generate();

    public CapturingMailSender Mail { get; } = new();

    /// <summary>Bộ kiểm ID token Google giả — test tự phát token (không gọi tới Google).</summary>
    public FakeGoogleTokenValidator Google { get; } = new();

    /// <summary>Bộ kiểm access token Facebook giả — test tự phát token (không gọi tới Facebook).</summary>
    public FakeFacebookTokenValidator Facebook { get; } = new();

    /// <summary>"Máy chủ ảnh" Google/Facebook giả: địa chỉ → nội dung ảnh.</summary>
    public FakeAvatarDownloader Pictures { get; } = new();
    public FakeAvatarStore Avatars { get; } = new();

    public IdentityTestFactory()
    {
        using var ctx = new IdentityServiceDbContext(new DbContextOptionsBuilder<IdentityServiceDbContext>()
            .UseSqlServer(TestConn).Options);
        ctx.Database.EnsureDeleted();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // UseSetting: có hiệu lực ngay từ lúc Program đọc cấu hình (khóa ký được nạp trước builder.Build()).
        builder.UseSetting("ConnectionStrings:IdentityDb", TestConn);
        builder.UseSetting(JwtSigningKey.ConfigKey, SigningKey);
        builder.UseSetting("App:PublicUrl", "http://localhost:5200");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMailSender>();
            services.AddSingleton<IMailSender>(Mail);
            services.RemoveAll<IGoogleTokenValidator>();
            services.AddSingleton<IGoogleTokenValidator>(Google);
            services.RemoveAll<IFacebookTokenValidator>();
            services.AddSingleton<IFacebookTokenValidator>(Facebook);
            services.RemoveAll<IExternalAvatarDownloader>();
            services.AddSingleton<IExternalAvatarDownloader>(Pictures);
            services.RemoveAll<IAvatarStore>();
            services.AddSingleton<IAvatarStore>(Avatars);
            services.AddMassTransitTestHarness();
        });
    }
}
