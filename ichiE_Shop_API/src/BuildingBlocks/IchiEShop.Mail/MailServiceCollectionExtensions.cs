using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Mail;

public static class MailServiceCollectionExtensions
{
    /// <summary>
    /// Chọn cách gửi thư: khai báo <c>Email:Smtp:Host</c> thì gửi THẬT qua SMTP, để trống thì ghi thư ra file
    /// (tiện chạy máy mình và chấm đồ án). Mật khẩu SMTP đặt ở user-secrets / biến môi trường, không vào appsettings.
    /// </summary>
    public static IServiceCollection AddIchiEMail(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<MailOptions>(config.GetSection(MailOptions.SectionName));
        services.AddSingleton<IMailImageSource, HttpMailImageSource>();
        var host = config[$"{MailOptions.SectionName}:Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
            services.AddSingleton<IMailSender, FileMailSender>();
        else
            services.AddSingleton<IMailSender, SmtpMailSender>();
        return services;
    }
}
