using System.Net.Http.Headers;
using System.Net.Http.Json;
using IchiEShop.Application.Common;

namespace IchiEShop.WebMvc.Services;

public class ApiClient
{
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

    public async Task<T?> GetAsync<T>(string url)
    {
        AttachToken();
        try
        {
            var wrapper = await _http.GetFromJsonAsync<ApiResponse<T>>(url);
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
