using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs.Common;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Services;

/// <summary>Nút "Xuất file" ở các trang quản lý: lấy dữ liệu qua API rồi trả file CSV (định dạng ở <see cref="CsvBuilder"/>).</summary>
public static class AdminExport
{
    private const int PageSize = 100;
    private const int MaxPages = 200;   // trần an toàn: 20.000 dòng

    /// <summary>Ghép đường dẫn API + bộ lọc; bỏ qua tham số rỗng, mã hóa giá trị.</summary>
    public static string Url(string path, params (string Key, string? Value)[] args)
    {
        var parts = args.Where(a => !string.IsNullOrWhiteSpace(a.Value))
            .Select(a => $"{a.Key}={Uri.EscapeDataString(a.Value!.Trim())}");
        var query = string.Join('&', parts);
        return query.Length == 0 ? path : $"{path}?{query}";
    }

    /// <summary>Lấy TẤT CẢ các trang của một API phân trang (API giới hạn tối đa 100 dòng/trang).</summary>
    /// <param name="url">Đường dẫn API, đã có sẵn bộ lọc; có thể chưa có dấu <c>?</c>.</param>
    public static async Task<List<T>> FetchAllAsync<T>(ApiClient api, string url)
    {
        var all = new List<T>();
        var sep = url.Contains('?') ? '&' : '?';
        for (var page = 1; page <= MaxPages; page++)
        {
            var paged = await api.GetAsync<PagedResult<T>>($"{url}{sep}page={page}&pageSize={PageSize}");
            if (paged is null || paged.Items.Count == 0) break;
            all.AddRange(paged.Items);
            if (all.Count >= paged.TotalItems) break;
        }
        return all;
    }

    public static FileContentResult Csv(ControllerBase controller, string baseName, string[] headers, IEnumerable<object?[]> rows)
        => controller.File(CsvBuilder.Build(headers, rows),
            "text/csv; charset=utf-8", $"{baseName}-{DateTime.Now:yyyyMMdd-HHmm}.csv");
}
