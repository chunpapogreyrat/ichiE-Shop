using IchiEShop.ServiceDefaults;
using Serilog;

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
    var proxy = builder.Services.AddReverseProxy()
        .LoadFromConfig(builder.Configuration.GetSection("Yarp"));
    // Docker Compose (G5): địa chỉ "http://catalog:8080/" là TÊN service; chạy "--scale catalog=3" thì DNS nội bộ của Docker
    // trả 3 IP. Bộ phân giải DNS của YARP tách một địa chỉ thành mọi IP (làm mới 10 giây/lần — bản mới bật lên / bản tắt
    // đi đều được nhận ra) để Gateway chia tải giữa các bản. Chạy dev thường (localhost) thì tắt.
    if (builder.Configuration.GetValue<bool>("Gateway:DnsDiscovery"))
        proxy.AddDnsDestinationResolver(o =>
        {
            o.RefreshPeriod = TimeSpan.FromSeconds(10);
            o.AddressFamily = System.Net.Sockets.AddressFamily.InterNetwork;
        });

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
