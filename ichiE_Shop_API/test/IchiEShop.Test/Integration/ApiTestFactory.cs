using IchiEShop.Testing;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Mail;
using IchiEShop.Test.TestSupport;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IchiEShop.Test.Integration;

/// <summary>
/// Core API chạy thật trên SQL Server (CSDL test riêng, xóa trắng mỗi lần chạy). Từ microservice G2 Core không còn
/// đăng nhập: test tự ký token bằng <see cref="TestTokens"/> (đóng vai Identity service), Core kiểm bằng khóa công khai.
/// RabbitMQ thay bằng bộ test trong bộ nhớ của MassTransit — gửi được sự kiện UserAccountChanged vào Core như thật.
/// </summary>
public class ApiTestFactory : WebApplicationFactory<Program>
{
    public const string TestConn =
        "Server=localhost;Database=IchiEShopDb_IntegrationTest;Trusted_Connection=True;" +
        "TrustServerCertificate=True;MultipleActiveResultSets=True";

    public const string VnPayTmnCode = "ITEST001";
    public const string VnPaySecret = "INTEGRATIONTESTSECRET0123456789AB";

    /// <summary>Ảnh tải lên trong lúc chạy test (thay cho LocalFileStorage — không ghi file thật vào wwwroot/uploads).</summary>
    public FakeFileStorage Storage { get; } = new();

    /// <summary>Thư Core gửi trong lúc chạy test (không ghi file, không gửi thật).</summary>
    public RecordingMail Mail { get; } = new();

    /// <summary>Thay lời gọi Claude API: luôn gợi ý sản phẩm số 5, không ra mạng.</summary>
    private sealed class FakeAssistantModel : IAssistantModel
    {
        public Task<AssistantModelAnswer> AskAsync(string instructions, IReadOnlyList<AssistantModelTurn> history, string question, CancellationToken ct) =>
            Task.FromResult(new AssistantModelAnswer("Mẫu này hợp nè.", [5], false));
    }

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
        // UseSetting: có hiệu lực ngay lúc Program đăng ký xác thực JWT (đọc cấu hình trước builder.Build()).
        builder.UseSetting("ConnectionStrings:IchiEShopDb", TestConn);
        builder.UseSetting("Jwt:PublicKey", TestTokens.PublicKeyBase64);
        builder.UseSetting("Jwt:MetadataAddress", "");
        // Cổng VNPay giả cho test: mã website + chuỗi bí mật tự đặt (test tự ký dữ liệu "VNPay gửi về" bằng cùng khóa).
        builder.UseSetting("VnPay:TmnCode", VnPayTmnCode);
        builder.UseSetting("VnPay:HashSecret", VnPaySecret);
        builder.UseSetting("Assistant:ApiKey", "khoa-thu");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage>(Storage);
            services.RemoveAll<IMailSender>();
            services.AddSingleton<IMailSender>(Mail);
            services.RemoveAll<IAssistantModel>();
            services.AddSingleton<IAssistantModel, FakeAssistantModel>();
            services.AddMassTransitTestHarness();
        });
    }
}
