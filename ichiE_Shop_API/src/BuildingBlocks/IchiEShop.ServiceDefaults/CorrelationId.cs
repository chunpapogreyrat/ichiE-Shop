using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Serilog.Context;

namespace IchiEShop.ServiceDefaults;

/// <summary>
/// Mã tương quan <c>X-Correlation-Id</c>: một yêu cầu của khách đi qua nhiều service (MVC → Gateway → Core/Identity/…)
/// mang cùng một mã, ghi vào mọi dòng log (thuộc tính <c>CorrelationId</c>) và trả về trong header phản hồi — tra log
/// theo mã này là thấy cả chuỗi xử lý ở mọi service. Mã do client gửi chỉ được nhận khi đúng dạng (chữ/số/gạch ngang,
/// tối đa 64 ký tự), sai thì tạo mã mới — không để chuỗi lạ chui vào log.
/// </summary>
public static class CorrelationId
{
    public const string HeaderName = "X-Correlation-Id";

    public static bool IsValid(string? value) =>
        !string.IsNullOrEmpty(value) && value.Length <= 64 && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    /// <summary>Đặt sớm trong pipeline (ngay sau <c>UseForwardedHeaders</c>) để log của các bước sau đều có mã.</summary>
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        var id = ctx.Request.Headers[HeaderName].ToString();
        if (!IsValid(id))
        {
            id = Guid.NewGuid().ToString("N");
            ctx.Request.Headers[HeaderName] = id;   // Gateway chuyển tiếp nguyên header của request → service phía sau nhận cùng mã
        }
        ctx.Response.OnStarting(() =>
        {
            ctx.Response.Headers[HeaderName] = id;
            return Task.CompletedTask;
        });
        using (LogContext.PushProperty("CorrelationId", id))
            await next();
    });
}

/// <summary>Gắn mã tương quan của request hiện tại vào lời gọi HttpClient đi ra (MVC → Gateway).</summary>
public sealed class CorrelationIdHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var id = accessor.HttpContext?.Request.Headers[CorrelationId.HeaderName].ToString();
        if (CorrelationId.IsValid(id) && !request.Headers.Contains(CorrelationId.HeaderName))
            request.Headers.TryAddWithoutValidation(CorrelationId.HeaderName, id);
        return base.SendAsync(request, cancellationToken);
    }
}
