using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using IchiEShop.Application.Common;
using Microsoft.AspNetCore.Http;

namespace IchiEShop.WebMvc.Services;

/// <summary>Kết quả một lần hỏi API: có dữ liệu, API trả 404, hoặc chưa hỏi được.</summary>
public enum ApiFetch { Ok, NotFound, Failed }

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

    public async Task<T?> GetAsync<T>(string url) => (await FetchAsync<T>(url)).Data;

    /// <summary>
    /// Như <see cref="GetAsync{T}"/> nhưng phân biệt "API nói không có" (404) với "chưa hỏi được" (mất mạng, 5xx, 429…).
    /// Dùng khi câu trả lời "không có" kéo theo việc xóa dữ liệu của khách, vd bỏ một dòng khỏi giỏ.
    /// </summary>
    public async Task<(ApiFetch Status, T? Data)> FetchAsync<T>(string url)
    {
        AttachToken();
        try
        {
            using var resp = await _http.GetAsync(url);
            NoteUnauthorized(resp.StatusCode);
            if (resp.StatusCode == HttpStatusCode.NotFound) return (ApiFetch.NotFound, default);
            if (!resp.IsSuccessStatusCode) return (ApiFetch.Failed, default);
            var wrapper = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>();
            return wrapper is { Success: true, Data: not null } ? (ApiFetch.Ok, wrapper.Data) : (ApiFetch.Failed, default);
        }
        catch
        {
            return (ApiFetch.Failed, default);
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

    /// <summary>Chuyển tiếp một file (multipart/form-data) lên API — dùng cho upload ảnh (Sprint B4). MVC không lưu
    /// file trực tiếp, chỉ chuyển tiếp stream cho API xử lý (đúng nguyên tắc: mọi ghi dữ liệu đi qua API).</summary>
    public Task<(bool ok, T? data, string? error)> PostFileAsync<T>(string url, IFormFile file, IDictionary<string, string?>? fields = null, string fieldName = "file")
        => SendFileAsync<T>(HttpMethod.Post, url, file, fields, fieldName);

    /// <summary>Như <see cref="PostFileAsync{T}"/> nhưng PUT, dùng khi sửa và file là TÙY CHỌN (không đổi ảnh thì không gửi file).</summary>
    public Task<(bool ok, T? data, string? error)> PutFileAsync<T>(string url, IFormFile? file, IDictionary<string, string?>? fields = null, string fieldName = "file")
        => SendFileAsync<T>(HttpMethod.Put, url, file, fields, fieldName);

    /// <summary>Gửi nhiều file cùng các trường của form (ảnh kèm bài viết/ký gửi — R15).</summary>
    public Task<(bool ok, T? data, string? error)> PostFilesAsync<T>(string url, IEnumerable<IFormFile> files, IDictionary<string, string?>? fields = null, string fieldName = "files")
        => SendFilesAsync<T>(HttpMethod.Post, url, files, fields, fieldName);

    private Task<(bool ok, T? data, string? error)> SendFileAsync<T>(HttpMethod method, string url, IFormFile? file, IDictionary<string, string?>? fields, string fieldName)
        => SendFilesAsync<T>(method, url, file is null ? Array.Empty<IFormFile>() : new[] { file }, fields, fieldName);

    private async Task<(bool ok, T? data, string? error)> SendFilesAsync<T>(HttpMethod method, string url, IEnumerable<IFormFile> files, IDictionary<string, string?>? fields, string fieldName)
    {
        AttachToken();
        var streams = new List<Stream>();
        try
        {
            using var content = new MultipartFormDataContent();
            foreach (var file in files.Where(f => f.Length > 0))
            {
                var stream = file.OpenReadStream();
                streams.Add(stream);
                var streamContent = new StreamContent(stream);
                if (!string.IsNullOrEmpty(file.ContentType))
                    streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
                content.Add(streamContent, fieldName, file.FileName);
            }
            if (fields is not null)
                foreach (var (key, value) in fields)
                    content.Add(new StringContent(value ?? string.Empty), key);

            using var request = new HttpRequestMessage(method, url) { Content = content };
            var resp = await _http.SendAsync(request);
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
        finally
        {
            foreach (var st in streams) await st.DisposeAsync();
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
