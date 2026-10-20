using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Sau Cloudflare (ReverseProxy:Mode = Cloudflare): IP khách thật lấy từ CF-Connecting-IP, chỉ tin khi kết nối đến
// từ dải IP Cloudflare/localhost — xem Application/Common/ReverseProxy và docs/trien-khai.md §11.
if (IchiEShop.Application.Common.ReverseProxy.IsCloudflare(builder.Configuration[IchiEShop.Application.Common.ReverseProxy.ModeKey]))
{
    var extraNetworks = builder.Configuration.GetSection(IchiEShop.Application.Common.ReverseProxy.ExtraNetworksKey).Get<string[]>();
    builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
                           | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
        o.ForwardedForHeaderName = IchiEShop.Application.Common.ReverseProxy.CloudflareClientIpHeader;
        o.ForwardLimit = 1;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
        foreach (var network in IchiEShop.Application.Common.ReverseProxy.TrustedNetworks(extraNetworks))
            o.KnownIPNetworks.Add(network);
    });
    // App chỉ nghe http nội bộ (cloudflared → localhost) nên không tự biết cổng HTTPS: thiếu dòng này thì khách gõ
    // http:// sẽ không được chuyển sang https:// mà gặp lỗi 500 (cookie Secure/chống CSRF từ chối request http).
    builder.Services.AddHttpsRedirection(o => o.HttpsPort = 443);
}

// Cookie đăng nhập / giỏ hàng / chống CSRF chỉ gửi qua HTTPS khi chạy thật (máy dev chạy http nên giữ theo request).
var cookieSecure = builder.Environment.IsDevelopment()
    ? Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest
    : Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
builder.Services.AddAntiforgery(o => o.Cookie.SecurePolicy = cookieSecure);

builder.Services.AddControllersWithViews(options =>
    options.Filters.Add<IchiEShop.WebMvc.Filters.ExpiredSessionFilter>());
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o => { o.IdleTimeout = TimeSpan.FromHours(1); o.Cookie.HttpOnly = true; o.Cookie.IsEssential = true; o.Cookie.SecurePolicy = cookieSecure; });
builder.Services.AddScoped<IchiEShop.WebMvc.Services.CartService>();
builder.Services.AddScoped<IchiEShop.WebMvc.Services.CartLineBuilder>();
builder.Services.AddScoped<CookieSignInService>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IchiEShop.WebMvc.Services.NavDataService>();
builder.Services.AddIchiERateLimits();   // giới hạn tần suất form công khai / đăng nhập (RateLimits)

builder.Services.AddHttpClient<ApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"]!);
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.LogoutPath = "/Auth/Logout";
        options.AccessDeniedPath = "/Auth/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        // Không gia hạn trượt: cookie hết hạn cùng lúc với JWT (xem CookieSignInService).
        options.SlidingExpiration = false;
        options.Cookie.SecurePolicy = cookieSecure;
        // Khu vực /Admin có trang đăng nhập riêng (giao diện admin-login).
        options.Events.OnRedirectToLogin = ctx =>
        {
            var target = ctx.Request.Path.StartsWithSegments("/Admin")
                ? "/Admin/Login?returnUrl=" + Uri.EscapeDataString(ctx.Request.Path + ctx.Request.QueryString)
                : ctx.RedirectUri;
            ctx.Response.Redirect(target);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.Redirect(ctx.Request.Path.StartsWithSegments("/Admin") ? "/Admin/Login?denied=1" : ctx.RedirectUri);
            return Task.CompletedTask;
        };
    });

var app = builder.Build();

// Phải chạy ĐẦU TIÊN: các bước sau (giới hạn tần suất, HTTPS redirect, log) dùng IP/giao thức đã được sửa lại.
app.UseForwardedHeaders();

// Header bảo mật cơ bản cho mọi phản hồi (Application/Common/SecurityHeaders)
app.Use(async (ctx, next) =>
{
    foreach (var (name, value) in IchiEShop.Application.Common.SecurityHeaders.Values)
        ctx.Response.Headers[name] = value;
    await next();
});


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
// 404 (đường dẫn sai hoặc action trả NotFound()) → trang 404 của thiết kế; xem HomeController.StatusCodePage
app.UseStatusCodePagesWithReExecute("/Home/StatusCodePage/{0}");

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
