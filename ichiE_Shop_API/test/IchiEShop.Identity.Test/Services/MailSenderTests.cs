using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Infrastructure;
using IchiEShop.Identity.Infrastructure.Mail;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IchiEShop.Identity.Test.Services;

/// <summary>
/// Gửi thư: khai báo máy chủ SMTP thì gửi THẬT, để trống thì ghi thư ra file (tiện chạy máy mình và chấm đồ án).
/// </summary>
public class MailSenderTests
{
    private static IMailSender ResolveSender(params (string Key, string? Value)[] settings)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => new KeyValuePair<string, string?>(s.Key, s.Value)))
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIchiEMail(config);
        return services.BuildServiceProvider().GetRequiredService<IMailSender>();
    }

    [Fact]
    public void KhongKhaiBaoMayChu_ThiGhiThuRaFile()
    {
        Assert.IsType<FileMailSender>(ResolveSender());
        Assert.IsType<FileMailSender>(ResolveSender(("Email:Smtp:Host", "")));
        Assert.IsType<FileMailSender>(ResolveSender(("Email:Smtp:Host", "   ")));
    }

    [Fact]
    public void CoKhaiBaoMayChu_ThiGuiThat() =>
        Assert.IsType<SmtpMailSender>(ResolveSender(("Email:Smtp:Host", "smtp.ichie.test")));

    [Fact]
    public void DocDuocCauHinhTuAppsettings()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:From"] = "Shop <shop@ichie.vn>",
            ["Email:Smtp:Host"] = "smtp.gmail.com",
            ["Email:Smtp:Port"] = "465",
            ["Email:Smtp:User"] = "shop@ichie.vn",
            ["Email:Smtp:Security"] = "SslOnConnect",
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIchiEMail(config);

        var o = services.BuildServiceProvider()
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<MailOptions>>().Value;

        Assert.Equal("Shop <shop@ichie.vn>", o.From);
        Assert.Equal(("smtp.gmail.com", 465, "shop@ichie.vn"), (o.Smtp.Host, o.Smtp.Port, o.Smtp.User));
        Assert.True(o.Smtp.IsConfigured);
    }

    [Theory]
    [InlineData("", 587, SecureSocketOptions.StartTlsWhenAvailable)]   // mặc định: dùng TLS nếu máy chủ hỗ trợ
    [InlineData("Auto", 465, SecureSocketOptions.SslOnConnect)]        // cổng 465 luôn là SSL ngay từ đầu
    [InlineData("Auto", 25, SecureSocketOptions.StartTlsWhenAvailable)]
    [InlineData("None", 25, SecureSocketOptions.None)]                 // máy chủ thư thử trong Docker
    [InlineData("starttls", 587, SecureSocketOptions.StartTls)]        // không phân biệt hoa thường
    [InlineData("SslOnConnect", 465, SecureSocketOptions.SslOnConnect)]
    [InlineData("ssl", 465, SecureSocketOptions.SslOnConnect)]
    public void ChonDungCachMaHoaKetNoi(string security, int port, SecureSocketOptions mongDoi) =>
        Assert.Equal(mongDoi, SmtpMailSender.SecurityFor(new SmtpOptions { Security = security, Port = port }));

    [Fact]
    public void MacDinhCuaCauHinh()
    {
        var o = new MailOptions();
        Assert.False(o.Smtp.IsConfigured);          // chưa khai báo máy chủ
        Assert.Equal(587, o.Smtp.Port);
        Assert.Contains("@", o.From);               // người gửi phải là địa chỉ hợp lệ
        Assert.True(new SmtpOptions { Host = "smtp.gmail.com" }.IsConfigured);
    }
}
