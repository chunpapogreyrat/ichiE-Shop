using System.Net.Http.Json;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

/// <summary>
/// Gọi API ZaloPay v2 (form-urlencoded, trả JSON). Lỗi mạng / ZaloPay quá tải → <see cref="BusinessException"/> với câu
/// tiếng Việt; không ghi khóa hay mac vào nhật ký (HttpClient này tắt logger mặc định).
/// </summary>
public class ZaloPayGateway : IZaloPayGateway
{
    private readonly HttpClient _http;
    private readonly ZaloPayOptions _options;
    private readonly ILogger<ZaloPayGateway> _logger;

    public ZaloPayGateway(HttpClient http, IOptions<ZaloPayOptions> options, ILogger<ZaloPayGateway> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public Task<ZaloPayCreateResponse> CreateOrderAsync(IReadOnlyDictionary<string, string> form, CancellationToken ct = default) =>
        PostAsync<ZaloPayCreateResponse>("create", form, ct);

    public Task<ZaloPayQueryResponse> QueryAsync(IReadOnlyDictionary<string, string> form, CancellationToken ct = default) =>
        PostAsync<ZaloPayQueryResponse>("query", form, ct);

    private async Task<T> PostAsync<T>(string path, IReadOnlyDictionary<string, string> form, CancellationToken ct)
    {
        var url = _options.Endpoint.TrimEnd('/') + "/" + path;
        try
        {
            using var response = await _http.PostAsync(url, new FormUrlEncodedContent(form), ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("ZaloPay {Path} trả HTTP {Status}.", path, (int)response.StatusCode);
                throw new BusinessException("Chưa kết nối được tới ZaloPay, bạn thử lại sau ít phút nhé.");
            }
            return await response.Content.ReadFromJsonAsync<T>(ct)
                   ?? throw new BusinessException("ZaloPay trả dữ liệu không đọc được, bạn thử lại sau nhé.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            _logger.LogWarning("Gọi ZaloPay {Path} lỗi: {Error}.", path, ex.GetType().Name);
            throw new BusinessException("Chưa kết nối được tới ZaloPay, bạn thử lại sau ít phút nhé.");
        }
    }
}
