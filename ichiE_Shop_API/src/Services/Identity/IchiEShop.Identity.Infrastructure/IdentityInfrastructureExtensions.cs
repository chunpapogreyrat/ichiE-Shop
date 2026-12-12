using IchiEShop.Mail;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Application.Services;
using IchiEShop.Identity.Domain;
using IchiEShop.Identity.Infrastructure.Avatars;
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

        // Đăng nhập bằng Google: chỉ cần Client ID (mục "Google"); để trống thì nút Google ẩn và API báo chưa bật.
        services.Configure<GoogleAuthOptions>(config.GetSection(GoogleAuthOptions.Section));
        services.AddSingleton<IGoogleTokenValidator, GoogleTokenValidator>();   // giữ bộ đệm khóa công khai Google

        // Đăng nhập bằng Facebook: App ID (mục "Facebook"), App Secret tùy chọn. Token nằm trong query string của Graph API
        // → tắt ghi nhật ký yêu cầu của HttpClient này để token khách không lọt vào log.
        services.Configure<FacebookAuthOptions>(config.GetSection(FacebookAuthOptions.Section));
        services.AddHttpClient<IFacebookTokenValidator, FacebookTokenValidator>(c => c.Timeout = TimeSpan.FromSeconds(10))
            .RemoveAllLoggers();

        // Ảnh đại diện. Bộ tải ảnh Google/Facebook: không tự chuyển hướng (mỗi chặng đều kiểm tên miền), không ghi nhật ký yêu
        // cầu (địa chỉ ảnh Facebook kèm chữ ký truy cập).
        services.AddSingleton<IAvatarStore, LocalAvatarStore>();
        services.AddScoped<IAvatarService, AvatarService>();
        services.AddHttpClient<IExternalAvatarDownloader, ExternalAvatarDownloader>()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();

        services.AddScoped<IExternalEmailOtpService, ExternalEmailOtpService>();
        services.AddScoped<IExternalSignInService, ExternalSignInService>();

        // Identity chỉ PHÁT sự kiện (UserAccountChanged), chưa nhận sự kiện nào.
        services.AddIchiEMessaging<IdentityServiceDbContext>(config, "identity");
        return services;
    }

}
