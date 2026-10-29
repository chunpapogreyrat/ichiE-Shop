using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace IchiEShop.ServiceDefaults;

public static class ServiceDefaultsExtensions
{
    private const string LogTemplate =
        "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {CorrelationId} {Message:lj}{NewLine}{Exception}";

    /// <summary>
    /// Serilog cho một service: ghi console + file <c>logs/{filePrefix}-YYYYMMDD.log</c> (giữ 7 ngày), mỗi dòng có tên
    /// service và mã tương quan. Gọi sau khi đã tạo bootstrap logger trong Program.cs.
    /// </summary>
    public static WebApplicationBuilder UseIchiESerilog(this WebApplicationBuilder builder, string serviceName, string filePrefix)
    {
        builder.Host.UseSerilog((ctx, _, cfg) => cfg
            .ReadFrom.Configuration(ctx.Configuration)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Service", serviceName)
            .WriteTo.Console(outputTemplate: LogTemplate)
            .WriteTo.File($"logs/{filePrefix}-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} " + LogTemplate));
        return builder;
    }

    /// <summary>
    /// Sau Cloudflare (<c>ReverseProxy:Mode = Cloudflare</c>): IP khách thật lấy từ <c>CF-Connecting-IP</c>, giao thức từ
    /// <c>X-Forwarded-Proto</c>, chỉ tin khi kết nối đến từ dải Cloudflare/localhost (xem <see cref="ReverseProxy"/> và
    /// docs/trien-khai.md §11). Nhớ gọi <c>app.UseForwardedHeaders()</c> đầu pipeline. Trả về true nếu đang bật.
    /// </summary>
    public static bool AddIchiEForwardedHeaders(this WebApplicationBuilder builder)
    {
        if (!ReverseProxy.IsCloudflare(builder.Configuration[ReverseProxy.ModeKey]))
            return false;

        var extraNetworks = builder.Configuration.GetSection(ReverseProxy.ExtraNetworksKey).Get<string[]>();
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.ForwardedForHeaderName = ReverseProxy.CloudflareClientIpHeader;
            o.ForwardLimit = 1;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
            foreach (var network in ReverseProxy.TrustedNetworks(extraNetworks))
                o.KnownIPNetworks.Add(network);
        });
        // App chỉ nghe http nội bộ (cloudflared → localhost) nên không tự biết cổng HTTPS: thiếu dòng này thì khách gõ
        // http:// sẽ không được chuyển sang https:// mà gặp lỗi 500 (cookie Secure/chống CSRF từ chối request http).
        builder.Services.AddHttpsRedirection(o => o.HttpsPort = 443);
        return true;
    }

    /// <summary>
    /// Hai địa chỉ kiểm sức khỏe:
    /// <list type="bullet">
    /// <item><c>/health</c> — tiến trình còn sống, trả lời được (không chạy kiểm tra phụ thuộc). Gateway/Docker dùng địa chỉ
    /// này để quyết định có khởi động lại service không: RabbitMQ tạm tắt thì service vẫn phục vụ (sự kiện nằm chờ trong
    /// outbox) nên không được coi là chết.</item>
    /// <item><c>/health/ready</c> — chạy mọi kiểm tra (vd kết nối RabbitMQ của MassTransit): 503 khi thiếu phụ thuộc.</item>
    /// </list>
    /// </summary>
    public static WebApplication MapIchiEHealthChecks(this WebApplication app)
    {
        app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready");
        return app;
    }

    /// <summary>
    /// Header <c>X-Instance</c> = tên máy / container đang trả lời (trong Docker là mã container). Chỉ bật khi
    /// <c>App:InstanceHeader = true</c> (Docker Compose) — để demo Gateway chia tải giữa nhiều bản của một service
    /// (<c>docker compose up --scale catalog=3</c>); tắt mặc định vì không cần lộ tên máy ra ngoài.
    /// </summary>
    public static WebApplication UseIchiEInstanceHeader(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("App:InstanceHeader")) return app;
        var instance = Environment.MachineName;
        app.Use((ctx, next) =>
        {
            ctx.Response.OnStarting(() =>
            {
                ctx.Response.Headers["X-Instance"] = instance;
                return Task.CompletedTask;
            });
            return next(ctx);
        });
        return app;
    }

    /// <summary>
    /// Gắn <see cref="SecurityHeaders"/> vào phản hồi lúc bắt đầu gửi, chỉ khi phản hồi chưa có — ở Gateway, phản hồi
    /// chuyển về từ service phía sau đã có sẵn các header này nên không bị nhân đôi.
    /// </summary>
    public static IApplicationBuilder UseIchiESecurityHeaders(this IApplicationBuilder app) => app.Use((ctx, next) =>
    {
        ctx.Response.OnStarting(() =>
        {
            foreach (var (name, value) in SecurityHeaders.Values)
                if (!ctx.Response.Headers.ContainsKey(name))
                    ctx.Response.Headers[name] = value;
            return Task.CompletedTask;
        });
        return next(ctx);
    });
}
