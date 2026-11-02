using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Application.Services;
using IchiEShop.Identity.Domain;
using IchiEShop.Identity.Infrastructure.Mail;
using IchiEShop.Identity.Infrastructure.Persistence;
using IchiEShop.Identity.Infrastructure.Security;
using IchiEShop.Messaging;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IchiEShop.Identity.Infrastructure;

public static class IdentityInfrastructureExtensions
{
    public static IServiceCollection AddIdentityServiceInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<IdentityServiceDbContext>(o => o.UseSqlServer(config.GetConnectionString("IdentityDb")));

        services.AddIdentityCore<AppUser>(options =>
            {
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<IdentityServiceDbContext>()
            .AddUserStore<AppUserStore>()   // ghi SecurityStampChangedAt mỗi lần đổi dấu bảo mật
            .AddErrorDescriber<VietnameseIdentityErrorDescriber>()
            .AddDefaultTokenProviders();    // cần cho token đặt lại mật khẩu
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = AccountRecoveryService.TokenLifetime);

        services.AddMemoryCache();
        services.TryAddSingleton<JwtSigningKey>();   // Program đăng ký sẵn bản đã nạp (để kiểm token của chính mình)
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddIchiEMail(config);
        services.AddScoped<IAccountTransaction, AccountTransaction>();
        services.AddScoped<IAccountRecoveryService, AccountRecoveryService>();

        // Identity chỉ PHÁT sự kiện (UserAccountChanged), chưa nhận sự kiện nào.
        services.AddIchiEMessaging<IdentityServiceDbContext>(config, "identity");
        return services;
    }

    /// <summary>
    /// Chọn cách gửi thư: khai báo <c>Email:Smtp:Host</c> thì gửi THẬT qua SMTP, để trống thì ghi thư ra file
    /// (tiện chạy máy mình và chấm đồ án). Mật khẩu SMTP đặt ở user-secrets / biến môi trường, không vào appsettings.
    /// </summary>
    public static IServiceCollection AddIchiEMail(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<MailOptions>(config.GetSection(MailOptions.SectionName));
        var host = config[$"{MailOptions.SectionName}:Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
            services.AddSingleton<IMailSender, FileMailSender>();
        else
            services.AddSingleton<IMailSender, SmtpMailSender>();
        return services;
    }
}
