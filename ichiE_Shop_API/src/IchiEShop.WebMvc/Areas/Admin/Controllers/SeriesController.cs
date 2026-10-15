using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Quản lý series (Sprint C1, CNPM FR-09) — thiết kế tĩnh chưa có trang này nên dùng nguyên khuôn trang Danh mục.</summary>
public class SeriesController : AdminBaseController
{
    private readonly ApiClient _api;
    public SeriesController(ApiClient api) => _api = api;

    private IActionResult FormResult(SeriesFormVm vm)
        => IsAjax() ? PartialView("_SeriesForm", vm) : View(vm);

    private static SaveSeriesDto ToDto(SeriesFormVm vm) => new()
    {
        Name = vm.Name,
        Slug = vm.Slug,
        Icon = vm.Icon,
        IsActive = vm.IsActive
    };

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var list = await _api.GetAsync<List<SeriesDto>>("api/series") ?? new();
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => FormResult(new SeriesFormVm { IsActive = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SeriesFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PostAsync<SeriesDto>("api/series", ToDto(vm));
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã tạo series.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không tạo được series.");
        return FormResult(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var x = await _api.GetAsync<SeriesDto>($"api/series/{id}");
        if (x is null) return NotFound();

        return FormResult(new SeriesFormVm
        {
            Id = x.Id,
            Name = x.Name,
            Slug = x.Slug,
            Icon = x.Icon,
            IsActive = x.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SeriesFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PutAsync<SeriesDto>($"api/series/{id}", ToDto(vm));
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã cập nhật series.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được series.");
        return FormResult(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/series/{id}");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa series." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export()
    {
        var items = await _api.GetAsync<List<SeriesDto>>("api/series") ?? new();
        return AdminExport.Csv(this, "series",
            new[] { "Series", "Slug", "Số sản phẩm", "Trạng thái" },
            items.Select(x => new object?[] { x.Name, x.Slug, x.ProductCount, x.IsActive ? "Hoạt động" : "Tạm ẩn" }));
    }
}
