using System.Net;
using System.Net.Sockets;
using IchiEShop.Gateway;
using IchiEShop.ServiceDefaults;
using Serilog;
using Yarp.ReverseProxy.Health;
using Yarp.ReverseProxy.ServiceDiscovery;

// API Gateway (YARP): cửa vào duy nhất của các service phía sau. Web MVC và trình duyệt (ảnh /uploads) chỉ biết địa chỉ
// Gateway (cổng 5100, giữ cổng cũ của Web API nên ApiBaseUrl của MVC và URL ảnh đã lưu trong CSDL không phải đổi);
// Gateway chọn service theo đường dẫn — bảng route ở appsettings.json, mục "Yarp". Xem docs/kien-truc-microservice.md.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.UseIchiESerilog("gateway", "gateway");
    builder.AddIchiEForwardedHeaders();

    builder.Services.AddHealthChecks();
    builder.Services.AddReverseProxy()
        .LoadFromConfig(builder.Configuration.GetSection("Yarp"));
    builder.Services.AddSingleton<IAvailableDestinationsPolicy, ReadyFirstDestinationsPolicy>();
    // Docker Compose (G5): địa chỉ "http://catalog:8080/" là TÊN service; chạy "--scale catalog=3" thì DNS nội bộ của Docker
    // trả 3 IP. Bộ phân giải tách một địa chỉ thành mọi IP và làm mới đều đặn (bản mới bật lên / bản tắt đi đều được nhận ra)
    // để Gateway chia tải giữa các bản. Không dùng AddDnsDestinationResolver có sẵn của YARP: gặp đúng lúc container đang bị
    // thay thì nó làm Gateway giữ IP cũ 5 phút — xem ResilientDnsDestinationResolver. Chạy dev thường (localhost) thì tắt.
    if (builder.Configuration.GetValue<bool>("Gateway:DnsDiscovery"))
    {
        builder.Services.AddSingleton(new DnsDiscoveryOptions());
        builder.Services.AddSingleton<HostLookup>((host, ct) => Dns.GetHostAddressesAsync(host, AddressFamily.InterNetwork, ct));
        builder.Services.AddSingleton<IDestinationResolver, ResilientDnsDestinationResolver>();
    }

    var app = builder.Build();
    // Sau Cloudflare: sửa IP/giao thức trước khi chuyển tiếp — YARP gửi X-Forwarded-For/Proto theo giá trị đã sửa,
    // service phía sau thấy "https" và IP khách thật (CF-Connecting-IP được chuyển nguyên).
    app.UseForwardedHeaders();
    app.UseCorrelationId();
    app.UseIchiESecurityHeaders();
    app.UseSerilogRequestLogging();

    app.MapIchiEHealthChecks();   // /health, /health/ready của riêng Gateway, không chuyển tiếp
    app.MapReverseProxy();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Gateway terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
