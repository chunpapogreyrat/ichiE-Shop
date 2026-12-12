using IchiEShop.ServiceDefaults;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Sau Cloudflare (ReverseProxy:Mode = Cloudflare): IP khách thật lấy từ CF-Connecting-IP, chỉ tin khi kết nối đến
// từ dải IP Cloudflare/localhost — xem ServiceDefaults/ReverseProxy và docs/trien-khai.md §11.
builder.AddIchiEForwardedHeaders();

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
builder.Services.AddHealthChecks();   // /health cho Docker Compose (G5)
builder.Services.AddIchiERateLimits();   // giới hạn tần suất form công khai / đăng nhập (RateLimits)

// ApiBaseUrl = API Gateway (cổng 5100) — MVC không gọi thẳng service nào. Mỗi lời gọi mang theo X-Correlation-Id
// của request hiện tại để log MVC → Gateway → service khớp nhau.
builder.Services.AddTransient<CorrelationIdHandler>();
builder.Services.AddHttpClient<ApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"]!);
}).AddHttpMessageHandler<CorrelationIdHandler>();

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
app.UseCorrelationId();
app.UseIchiESecurityHeaders();   // header bảo mật cơ bản cho mọi phản hồi (ServiceDefaults/SecurityHeaders)
var csp = IchiEShop.WebMvc.Helpers.ContentSecurityPolicy.Build(builder.Configuration["App:SelfUrl"] ?? builder.Configuration["ApiBaseUrl"]);
app.Use((ctx, next) =>
{
    ctx.Response.Headers.ContentSecurityPolicy = csp;
    return next(ctx);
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
app.MapIchiEHealthChecks();
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
