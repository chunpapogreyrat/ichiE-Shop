using System.Text.Json;
using IchiEShop.Application.Common;

namespace IchiEShop.WebApi.Middleware;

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
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException ex)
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
