using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

/// <summary>
/// Gọi SePay API v2 (<c>GET /transactions</c>, Bearer token). Lỗi mạng / 401 / 429 → <see cref="BusinessException"/>; không ghi
/// token vào nhật ký (HttpClient này tắt logger mặc định).
/// </summary>
public class SePayGateway : ISePayGateway
{
    private const int PerPage = 100;
    private const int MaxPages = 5;   // tối đa 500 giao dịch mỗi lần — đủ cho một shop nhỏ, tránh vượt 3 yêu cầu/giây
    private static readonly TimeSpan VnOffset = TimeSpan.FromHours(7);

    private readonly HttpClient _http;
    private readonly SePayOptions _options;
    private readonly ILogger<SePayGateway> _logger;

    public SePayGateway(HttpClient http, IOptions<SePayOptions> options, ILogger<SePayGateway> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SePayTransaction>> ListIncomingAsync(string? search, DateTime fromUtc, CancellationToken ct = default)
    {
        var from = (DateTime.SpecifyKind(fromUtc, DateTimeKind.Utc) + VnOffset).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var result = new List<SePayTransaction>();
        for (var page = 1; page <= MaxPages; page++)
        {
            var url = _options.ApiBase.TrimEnd('/') + "/transactions?transfer_type=in&transaction_date_sort=asc"
                      + $"&per_page={PerPage}&page={page}&transaction_date_from={Uri.EscapeDataString(from)}"
                      + (string.IsNullOrWhiteSpace(search) ? "" : "&q=" + Uri.EscapeDataString(search.Trim()));
            var body = await GetAsync(url, ct);
            result.AddRange(body.Data);
            if (body.Meta?.Pagination?.HasMore != true) break;
        }
        return result;
    }

    private async Task<SePayTransactionPage> GetAsync(string url, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiToken.Trim());
            using var response = await _http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("SePay từ chối token (401) — kiểm tra SEPAY_API_TOKEN và môi trường (Test mode ↔ sandbox).");
                throw new BusinessException("Chưa kết nối được SePay (sai khóa API).");
            }
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("SePay trả HTTP {Status}.", (int)response.StatusCode);
                throw new BusinessException("Chưa kết nối được SePay, thử lại sau ít phút.");
            }
            return await response.Content.ReadFromJsonAsync<SePayTransactionPage>(ct) ?? new SePayTransactionPage();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            _logger.LogWarning("Gọi SePay lỗi: {Error}.", ex.GetType().Name);
            throw new BusinessException("Chưa kết nối được SePay, thử lại sau ít phút.");
        }
    }
}
