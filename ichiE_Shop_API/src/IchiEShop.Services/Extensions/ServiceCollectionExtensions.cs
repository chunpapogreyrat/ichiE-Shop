using IchiEShop.Application.Interfaces.Common;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Infrastructure.Context;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Infrastructure.Repositories;
using IchiEShop.Mail;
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
            // Bản sao danh mục (microservice G4) — sự kiện từ Catalog service.
            x.AddConsumer<ProductCatalogChangedConsumer>();
            x.AddConsumer<CategoryCatalogChangedConsumer>();
            // Thư về đơn hàng (gửi qua outbox nên khách không phải chờ máy chủ thư).
            x.AddConsumer<OrderMailRequestedConsumer>();
            // Thư báo khách khi shop trả lời bình luận sản phẩm.
            x.AddConsumer<CommentReplyMailRequestedConsumer>();
        });
        services.AddScoped<IIntegrationEvents, OutboxIntegrationEvents>();
        services.AddIchiEMail(configuration);
        services.AddScoped<OrderMailService>();
        services.AddScoped<CommentReplyMailService>();
        // Thư quảng cáo: bộ gửi chạy nền trong Core, giãn cách + hạn mức theo mục "Newsletter".
        services.Configure<IchiEShop.Application.Common.NewsletterOptions>(configuration.GetSection(IchiEShop.Application.Common.NewsletterOptions.Section));
        services.AddSingleton<MailCampaignRenderCache>();
        services.AddSingleton<MailCampaignSignal>();
        services.AddScoped<MailCampaignRenderer>();
        services.AddScoped<MailCampaignSender>();
        services.AddHostedService<MailCampaignWorker>();
        // Cổng VNPay: mã website + chuỗi bí mật từ VnPay__TmnCode / VnPay__HashSecret (user-secrets hoặc biến môi trường).
        services.Configure<IchiEShop.Application.Common.VnPayOptions>(configuration.GetSection(IchiEShop.Application.Common.VnPayOptions.Section));
        // Ví ZaloPay (thay MoMo): AppId + Key1/Key2 từ ZaloPay__* (user-secrets hoặc biến môi trường). HttpClient tắt logger
        // mặc định để mac/khóa không lọt vào nhật ký.
        services.Configure<IchiEShop.Application.Common.ZaloPayOptions>(configuration.GetSection(IchiEShop.Application.Common.ZaloPayOptions.Section));
        services.AddHttpClient<IZaloPayGateway, ZaloPayGateway>(c => c.Timeout = TimeSpan.FromSeconds(15)).RemoveAllLoggers();
        // SePay: tự xác nhận đơn chuyển khoản (token SePay__ApiToken + tài khoản nhận tiền). Dịch vụ nền quét giao dịch định kỳ.
        services.Configure<IchiEShop.Application.Common.SePayOptions>(configuration.GetSection(IchiEShop.Application.Common.SePayOptions.Section));
        services.AddHttpClient<ISePayGateway, SePayGateway>(c => c.Timeout = TimeSpan.FromSeconds(15)).RemoveAllLoggers();
        services.AddHostedService<SePayPollingWorker>();
        // Đơn trả trước quá hạn chưa thanh toán → tự hủy, trả hàng về kho (mục "Orders").
        services.Configure<IchiEShop.Application.Common.OrderOptions>(configuration.GetSection(IchiEShop.Application.Common.OrderOptions.Section));
        services.AddSingleton(sp => new IchiEShop.Application.Common.UnpaidOrderPolicy(
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<IchiEShop.Application.Common.OrderOptions>>().Value,
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<IchiEShop.Application.Common.SePayOptions>>().Value));
        services.AddHostedService<UnpaidOrderWorker>();
        // Trợ lý AI trong khung chat: khóa từ Assistant__ApiKey; để trống thì khung chat chỉ dẫn sang Zalo / Messenger.
        // Gemini, Cloudflare hay Claude tùy tên mô hình. Hai bên đầu có thể thử hai mô hình lần lượt nên mỗi lần chờ ngắn hơn.
        services.Configure<IchiEShop.Application.Common.AssistantOptions>(configuration.GetSection(IchiEShop.Application.Common.AssistantOptions.Section));
        services.AddHttpClient<GeminiAssistantModel>(c => c.Timeout = TimeSpan.FromSeconds(18)).RemoveAllLoggers();
        services.AddHttpClient<CloudflareAssistantModel>(c => c.Timeout = TimeSpan.FromSeconds(18)).RemoveAllLoggers();
        services.AddHttpClient<ClaudeAssistantModel>(c => c.Timeout = TimeSpan.FromSeconds(35)).RemoveAllLoggers();
        services.AddTransient<IAssistantModel>(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<IchiEShop.Application.Common.AssistantOptions>>().Value;
            if (options.UsesGemini) return sp.GetRequiredService<GeminiAssistantModel>();
            return options.UsesCloudflare ? sp.GetRequiredService<CloudflareAssistantModel>() : sp.GetRequiredService<ClaudeAssistantModel>();
        });

        return services;
    }

    public static IServiceCollection AddIchiEShopServices(this IServiceCollection services)
    {
        // Sản phẩm / danh mục / thương hiệu / series đã chuyển sang Catalog service (microservice G4); Core chỉ giữ bản sao.
        services.AddScoped<CatalogReplicaService>();
        services.AddScoped<IBannerService, BannerService>();
        services.AddScoped<IStaticPageService, StaticPageService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IProductCommentService, ProductCommentService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IRevenueService, RevenueService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<IWishlistService, WishlistService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IVnPayService, VnPayService>();
        services.AddScoped<IZaloPayService, ZaloPayService>();
        services.AddScoped<ISePayService, SePayService>();
        services.AddScoped<IBlogService, BlogService>();
        services.AddScoped<IConsignmentService, ConsignmentService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<IAssistantQuota, AssistantQuota>();
        services.AddScoped<IAssistantService, AssistantService>();
        services.AddScoped<INewsletterService, NewsletterService>();
        services.AddScoped<IMailCampaignService, MailCampaignService>();
        services.AddUserDirectory<IchiEShopDbContext>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        return services;
    }
}
