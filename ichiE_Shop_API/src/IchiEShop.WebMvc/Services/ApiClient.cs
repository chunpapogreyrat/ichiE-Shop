using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using IchiEShop.Application.Common;

namespace IchiEShop.WebMvc.Services;

public class ApiClient
{
    /// <summary>
    /// Khóa trong <c>HttpContext.Items</c>: API trả 401 cho yêu cầu mang token → token hết hạn/không còn hợp lệ.
    /// <see cref="Filters.ExpiredSessionFilter"/> đọc cờ này để đăng xuất và đưa khách về trang đăng nhập
    /// (thay vì hiện trang trống như trước đây).
    /// </summary>
    public const string SessionExpiredKey = "ApiSessionExpired";

    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _ctx;

    public ApiClient(HttpClient http, IHttpContextAccessor ctx)
    {
        _http = http;
        _ctx = ctx;
    }

    private void AttachToken()
    {
        var token = _ctx.HttpContext?.User?.FindFirst("access_token")?.Value;
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    private void NoteUnauthorized(HttpStatusCode status)
    {
        // Chỉ tính khi yêu cầu CÓ mang token: khách vãng lai chạm API cần đăng nhập là chuyện khác (không phải phiên hết hạn).
        if (status == HttpStatusCode.Unauthorized && _http.DefaultRequestHeaders.Authorization is not null && _ctx.HttpContext is { } ctx)
            ctx.Items[SessionExpiredKey] = true;
    }

    public async Task<T?> GetAsync<T>(string url)
    {
        AttachToken();
        try
        {
            using var resp = await _http.GetAsync(url);
            NoteUnauthorized(resp.StatusCode);
            if (!resp.IsSuccessStatusCode) return default;
            var wrapper = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>();
            return wrapper is { Success: true } ? wrapper.Data : default;
        }
        catch
        {
            return default;
        }
    }

    public async Task<(bool ok, T? data, string? error)> PostAsync<T>(string url, object body)
    {
        AttachToken();
        try
        {
            var resp = await _http.PostAsJsonAsync(url, body);
            NoteUnauthorized(resp.StatusCode);
            var wrapper = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>();
            if (resp.IsSuccessStatusCode && wrapper is { Success: true })
                return (true, wrapper.Data, null);
            return (false, default, wrapper?.Message ?? "Đã có lỗi xảy ra.");
        }
        catch
        {
            return (false, default, "Không kết nối được máy chủ.");
        }
    }

    public async Task<(bool ok, T? data, string? error)> PutAsync<T>(string url, object body)
    {
        AttachToken();
        try
        {
            var resp = await _http.PutAsJsonAsync(url, body);
            NoteUnauthorized(resp.StatusCode);
            var wrapper = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>();
            if (resp.IsSuccessStatusCode && wrapper is { Success: true })
                return (true, wrapper.Data, null);
            return (false, default, wrapper?.Message ?? "Đã có lỗi xảy ra.");
        }
        catch
        {
            return (false, default, "Không kết nối được máy chủ.");
        }
    }

    public async Task<(bool ok, string? error)> DeleteAsync(string url)
    {
        AttachToken();
        try
        {
            var resp = await _http.DeleteAsync(url);
            NoteUnauthorized(resp.StatusCode);
            if (resp.IsSuccessStatusCode)
                return (true, null);
            var wrapper = await resp.Content.ReadFromJsonAsync<ApiResponse<object>>();
            return (false, wrapper?.Message ?? "Đã có lỗi xảy ra.");
        }
        catch
        {
            return (false, "Không kết nối được máy chủ.");
        }
    }
}
