using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Trang Kho hàng (Sprint C4, CNPM FR-10) — thiết kế chưa có trang này nên ghép từ component admin sẵn có.</summary>
public class InventoryController : AdminBaseController
{
    private readonly ApiClient _api;
    public InventoryController(ApiClient api) => _api = api;

    /// <summary>Một lựa chọn trong ô "Sản phẩm" của phiếu: sản phẩm không biến thể, hoặc từng biến thể của sản phẩm.</summary>
    public record StockTarget(string Value, string Label, int Stock);

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? type = null, int? productId = null)
    {
        var qs = $"api/inventory/movements?page={page}&pageSize=20";
        if (!string.IsNullOrWhiteSpace(type)) qs += $"&type={Uri.EscapeDataString(type)}";
        if (productId.HasValue) qs += $"&productId={productId}";
        var movements = await _api.GetAsync<PagedResult<StockMovementDto>>(qs) ?? new();

        // Danh sách chọn cho phiếu: sản phẩm có biến thể thì liệt kê từng biến thể (giá trị "productId:variantId").
        var products = (await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=100"))?.Items ?? new List<ProductDto>();
        var targets = new List<StockTarget>();
        foreach (var p in products.OrderBy(p => p.Name))
        {
            var variants = await _api.GetAsync<List<ProductVariantDto>>($"api/products/{p.Id}/variants") ?? new();
            if (variants.Count == 0) targets.Add(new StockTarget($"{p.Id}:", p.Name, p.StockQuantity));
            else targets.AddRange(variants.Select(v => new StockTarget($"{p.Id}:{v.Id}", $"{p.Name} — {v.Label}", v.StockQuantity)));
        }

        ViewBag.Targets = targets;
        ViewBag.Suppliers = await _api.GetAsync<List<SupplierDto>>("api/suppliers") ?? new List<SupplierDto>();
        ViewBag.Type = type;
        ViewBag.LowStockThreshold = InventoryRules.LowStockThreshold;
        return View(movements);
    }

    private static (int productId, int? variantId) ParseTarget(string? target)
    {
        var parts = (target ?? "").Split(':');
        int.TryParse(parts.ElementAtOrDefault(0), out var pid);
        int? vid = int.TryParse(parts.ElementAtOrDefault(1), out var v) ? v : null;
        return (pid, vid);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(string target, int quantity, int? supplierId, decimal? unitCost, string? note)
    {
        var (pid, vid) = ParseTarget(target);
        var (ok, data, error) = await _api.PostAsync<StockMovementDto>("api/inventory/import",
            new { productId = pid, variantId = vid, quantity, supplierId, unitCost, note });
        TempData[ok ? "Success" : "Error"] = ok
            ? $"Đã nhập {quantity} cho {data?.ProductName}{(data?.VariantName is null ? "" : " — " + data.VariantName)} (tồn: {data?.StockBefore} → {data?.StockAfter})."
            : (error ?? "Không nhập kho được.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjust(string target, int newQuantity, string? reason)
    {
        var (pid, vid) = ParseTarget(target);
        var (ok, data, error) = await _api.PostAsync<StockMovementDto>("api/inventory/adjust",
            new { productId = pid, variantId = vid, newQuantity, reason });
        TempData[ok ? "Success" : "Error"] = ok
            ? $"Đã điều chỉnh {data?.ProductName}{(data?.VariantName is null ? "" : " — " + data.VariantName)}: {data?.StockBefore} → {data?.StockAfter}."
            : (error ?? "Không điều chỉnh được.");
        return RedirectToAction(nameof(Index));
    }
}
