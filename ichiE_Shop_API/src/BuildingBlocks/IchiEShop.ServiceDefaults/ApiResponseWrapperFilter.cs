using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace IchiEShop.ServiceDefaults;

/// <summary>Bọc mọi kết quả action vào phong bì <see cref="ApiResponse{T}"/> — mọi service trả cùng một định dạng cho Web MVC.</summary>
public class ApiResponseWrapperFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context) { }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.Result is ObjectResult obj)
        {
            if (obj.Value is IApiResponse) return; // đã bọc rồi
            var status = obj.StatusCode ?? StatusCodes.Status200OK;
            obj.Value = status is >= 200 and < 300
                ? ApiResponse<object>.Ok(obj.Value)
                : ApiResponse<object>.Fail(ExtractMessage(obj.Value), obj.Value);
        }
        else if (context.Result is StatusCodeResult statusResult)
        {
            var status = statusResult.StatusCode;
            context.Result = new ObjectResult(
                status is >= 200 and < 300
                    ? ApiResponse<object>.Ok(null)
                    : ApiResponse<object>.Fail(DefaultMessage(status)))
            { StatusCode = status };
        }
    }

    private static string ExtractMessage(object? value)
    {
        if (value is null) return "Yêu cầu không hợp lệ.";
        var prop = value.GetType().GetProperty("message") ?? value.GetType().GetProperty("Message");
        return prop?.GetValue(value)?.ToString() ?? "Yêu cầu không hợp lệ.";
    }

    private static string DefaultMessage(int status) => status switch
    {
        404 => "Không tìm thấy tài nguyên.",
        401 => "Chưa đăng nhập.",
        403 => "Không có quyền truy cập.",
        _ => "Yêu cầu không hợp lệ."
    };
}
