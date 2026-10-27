using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace IchiEShop.ServiceDefaults;

/// <summary>Đổi exception thành phản hồi JSON có phong bì: lỗi nghiệp vụ → 400, xung đột cập nhật → 409, còn lại → 500.</summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BusinessException ex)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, ex.Message);
        }
        catch (Exception ex) when (IsConcurrencyConflict(ex))
        {
            // RowVersion của Product/Order/Coupon: hai người cùng mua món cuối, hai admin cùng sửa một bản ghi…
            // Giao dịch đã rollback, dữ liệu không hỏng — báo người dùng thử lại thay vì "lỗi hệ thống".
            _logger.LogWarning(ex, "Concurrency conflict");
            await WriteAsync(context, StatusCodes.Status409Conflict,
                "Dữ liệu vừa được người khác cập nhật (ví dụ sản phẩm vừa có người mua). Vui lòng tải lại và thử lại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            await WriteAsync(context, StatusCodes.Status500InternalServerError,
                "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.");
        }
    }

    /// <summary>
    /// <c>DbUpdateConcurrencyException</c> của EF Core — nhận theo tên kiểu để thư viện dùng chung không phải phụ thuộc
    /// EF (Gateway không dùng CSDL).
    /// </summary>
    private static bool IsConcurrencyConflict(Exception ex)
    {
        for (var t = ex.GetType(); t is not null; t = t.BaseType)
            if (t.FullName == "Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException") return true;
        return false;
    }

    private static async Task WriteAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        var json = JsonSerializer.Serialize(ApiResponse<object>.Fail(message),
            new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
        await context.Response.WriteAsync(json);
    }
}
