using System.Security.Cryptography;
using IchiEShop.Identity.Infrastructure.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IchiEShop.Identity.Test.Integration;

/// <summary>
/// Khóa riêng ký JWT thiếu / không đúng định dạng / quá yếu → Identity từ chối khởi động (không chạy với khóa đoán được).
/// Dừng ở bước nạp khóa nên không chạm CSDL. Cùng collection với test API để không dựng hai host song song (Serilog).
/// </summary>
[Collection("Identity")]
public class SigningKeyStartupTests
{
    private static string Flatten(Exception ex)
    {
        var text = new System.Text.StringBuilder();
        for (Exception? e = ex; e is not null; e = e.InnerException) text.AppendLine(e.Message);
        return text.ToString();
    }

    public static TheoryData<string> BadKeys()
    {
        using var weak = RSA.Create(1024);
        return new TheoryData<string> { "", "khong-phai-base64!", Convert.ToBase64String(new byte[64]), Convert.ToBase64String(weak.ExportPkcs8PrivateKey()) };
    }

    [Theory]
    [MemberData(nameof(BadKeys))]
    public void Startup_RejectsMissingMalformedOrWeakKey(string key)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting(JwtSigningKey.ConfigKey, key);
        });
        var ex = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("Jwt:SigningKey", Flatten(ex));
    }
}
