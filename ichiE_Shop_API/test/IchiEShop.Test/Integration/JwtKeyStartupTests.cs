using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IchiEShop.Test.Integration;

/// <summary>
/// Core không giữ khóa ký JWT (microservice G2) nhưng phải biết lấy khóa CÔNG KHAI của Identity ở đâu: thiếu cả
/// <c>Jwt:MetadataAddress</c> lẫn <c>Jwt:PublicKey</c>, hoặc khóa công khai sai định dạng → từ chối khởi động (không chạy
/// mà không kiểm được token). Dừng ở bước cấu hình nên không chạm CSDL.
/// Cùng collection với ApiIntegrationTests để hai bên không dựng host song song: Serilog bootstrap logger chỉ "đóng băng" được một lần.
/// </summary>
[Collection("Integration")]
public class JwtKeyStartupTests
{
    private static Exception Start(string metadataAddress, string publicKey)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Jwt:MetadataAddress", metadataAddress);
            builder.UseSetting("Jwt:PublicKey", publicKey);
        });
        return Assert.ThrowsAny<Exception>(() => factory.CreateClient());
    }

    private static string Flatten(Exception ex)
    {
        var text = new System.Text.StringBuilder();
        for (Exception? e = ex; e is not null; e = e.InnerException) text.AppendLine(e.Message);
        return text.ToString();
    }

    [Fact]
    public void Startup_RejectsMissingKeySource()
    {
        Assert.Contains("Jwt:MetadataAddress", Flatten(Start("", "")));
    }

    [Theory]
    [InlineData("khong-phai-base64!")]
    [InlineData("AAAA")]
    public void Startup_RejectsMalformedPublicKey(string key)
    {
        Assert.Contains("Jwt:PublicKey", Flatten(Start("", key)));
    }
}
