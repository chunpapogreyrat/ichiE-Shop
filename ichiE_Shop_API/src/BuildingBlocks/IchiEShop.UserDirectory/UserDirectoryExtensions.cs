using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.UserDirectory;

public static class UserDirectoryExtensions
{
    /// <summary>Bảng <c>UserDirectory</c> trong CSDL của service.</summary>
    public static ModelBuilder AddUserDirectory(this ModelBuilder builder)
    {
        builder.Entity<UserAccount>(e =>
        {
            e.ToTable("UserDirectory");
            e.Property(x => x.Id).HasMaxLength(450);
            e.Property(x => x.UserName).HasMaxLength(256);
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.FullName).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Role).HasMaxLength(30);
            e.Property(x => x.Status).HasMaxLength(30);
            e.Property(x => x.SecurityStamp).HasMaxLength(256);
        });
        return builder;
    }

    /// <summary>Dịch vụ bản sao tài khoản trên <typeparamref name="TDbContext"/>; nhớ thêm consumer bằng <see cref="AddUserDirectoryConsumer"/>.</summary>
    public static IServiceCollection AddUserDirectory<TDbContext>(this IServiceCollection services) where TDbContext : DbContext
        => services.AddScoped<IUserDirectoryService, UserDirectoryService<TDbContext>>();

    /// <summary>Nhận <c>UserAccountChanged</c> từ Identity — gọi trong cấu hình MassTransit của service.</summary>
    public static IBusRegistrationConfigurator AddUserDirectoryConsumer(this IBusRegistrationConfigurator x)
    {
        x.AddConsumer<UserAccountChangedConsumer>();
        return x;
    }
}
