using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace IchiEShop.Test.Integration;

/// <summary>
/// Khóa ký JWT không được phép thiếu / quá ngắn / là khóa cũ đã lộ: API phải từ chối khởi động
/// (thay vì chạy với khóa đoán được). Các ca này dừng ở bước cấu hình nên không chạm CSDL.
/// Cùng collection với ApiIntegrationTests để hai bên không dựng host song song: Serilog bootstrap logger chỉ "đóng băng" được một lần
/// (khi chạy song song thỉnh thoảng nổ "The logger is already frozen").
/// </summary>
[Collection("Integration")]
public class JwtKeyStartupTests
{
    private static Exception StartWithKey(string? key)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, cfg) =>
                cfg.AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Key"] = key }));
        });
        return Assert.ThrowsAny<Exception>(() => factory.CreateClient());
    }

    private static string Flatten(Exception ex)
    {
        var text = new System.Text.StringBuilder();
        for (var e = ex; e is not null; e = e.InnerException!) { text.AppendLine(e.Message); if (e.InnerException is null) break; }
        return text.ToString();
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short-key")]
    [InlineData("ichiE_Shop_Super_Secret_Dev_Key_2026_ChangeMe_9f3b1a7c8d2e")]   // khóa cũ đã bị commit lên GitHub
    public void Startup_RejectsMissingWeakOrLeakedJwtKey(string key)
    {
        var ex = StartWithKey(key);

        Assert.Contains("Jwt:Key", Flatten(ex));
    }
}
