using IchiEShop.Application.Interfaces.Common;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Caching.Extensions;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Context;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Infrastructure.Repositories;
using IchiEShop.Services.Identity;
using IchiEShop.Services.Mail;
using IchiEShop.Services.Services;
using IchiEShop.Services.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IchiEShop.Services.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIchiEShopInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<IchiEShopDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("IchiEShopDb"),
                // Truy vấn nạp nhiều collection (đơn: Items + Histories; sản phẩm: Images + Variants…) tách thành nhiều câu
                // SELECT thay vì một JOIN nhân bản dòng ("cartesian explosion") — EF cảnh báo 18 lần trong log (audit 2026-10-16).
                sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        services.AddScoped<Func<IchiEShopDbContext>>(provider =>
            () => provider.GetService<IchiEShopDbContext>()!);
        services.AddScoped<DbFactoryContext>();
        services.AddScoped<IApplicationDbContext, ApplicationDbContext>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.AllowedForNewUsers = true;
            options.User.RequireUniqueEmail = true;
        })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<IchiEShopDbContext>()
            .AddErrorDescriber<VietnameseIdentityErrorDescriber>()
            .AddDefaultTokenProviders();   // cần cho token đặt lại mật khẩu

        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = AccountRecoveryService.TokenLifetime);

        return services;
    }

    public static IServiceCollection AddIchiEShopServices(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddCacheServices();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<ISeriesService, SeriesService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IBannerService, BannerService>();
        services.AddScoped<IStaticPageService, StaticPageService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IRevenueService, RevenueService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<IWishlistService, WishlistService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IBlogService, BlogService>();
        services.AddScoped<IConsignmentService, ConsignmentService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddSingleton<IMailSender, FileMailSender>();
        services.AddScoped<IAccountRecoveryService, AccountRecoveryService>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        return services;
    }
}
