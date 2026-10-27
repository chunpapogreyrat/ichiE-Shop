using IchiEShop.Application.Interfaces.Common;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Caching.Extensions;
using IchiEShop.Infrastructure.Context;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Infrastructure.Repositories;
using IchiEShop.Messaging;
using IchiEShop.Services.Messaging;
using IchiEShop.UserDirectory;
using IchiEShop.Services.Services;
using IchiEShop.Services.Storage;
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

        // Tài khoản / đăng nhập đã chuyển sang Identity service (microservice G2). Core nhận sự kiện tài khoản qua RabbitMQ
        // (hàng đợi core-*) để giữ bản sao UserDirectory; outbox sẵn cho sự kiện Core phát ở các giai đoạn sau.
        services.AddIchiEMessaging<IchiEShopDbContext>(configuration, "core", x =>
        {
            x.AddUserDirectoryConsumer();
            // Saga đặt hàng + bản sao tồn kho (microservice G3) — sự kiện từ Inventory service.
            x.AddConsumer<StockReservedConsumer>();
            x.AddConsumer<StockReservationFailedConsumer>();
            x.AddConsumer<ProductStockChangedConsumer>();
        });
        services.AddScoped<IIntegrationEvents, OutboxIntegrationEvents>();

        return services;
    }

    public static IServiceCollection AddIchiEShopServices(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddCacheServices();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<ISeriesService, SeriesService>();
        services.AddScoped<IBannerService, BannerService>();
        services.AddScoped<IStaticPageService, StaticPageService>();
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
        services.AddUserDirectory<IchiEShopDbContext>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        return services;
    }
}
