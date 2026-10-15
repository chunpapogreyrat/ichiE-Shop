using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Quản lý thương hiệu (Sprint C1, CNPM FR-09) — thiết kế tĩnh chưa có trang này nên dùng nguyên khuôn trang Danh mục.</summary>
public class BrandsController : AdminBaseController
{
    private readonly ApiClient _api;
    public BrandsController(ApiClient api) => _api = api;

    private IActionResult FormResult(BrandFormVm vm)
        => IsAjax() ? PartialView("_BrandForm", vm) : View(vm);

    private static SaveBrandDto ToDto(BrandFormVm vm) => new()
    {
        Name = vm.Name,
        Slug = vm.Slug,
        Logo = vm.Logo,
        Position = vm.Position,
        IsActive = vm.IsActive
    };

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var list = await _api.GetAsync<List<BrandDto>>("api/brands") ?? new();
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => FormResult(new BrandFormVm { IsActive = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BrandFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PostAsync<BrandDto>("api/brands", ToDto(vm));
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã tạo thương hiệu.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không tạo được thương hiệu.");
        return FormResult(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var x = await _api.GetAsync<BrandDto>($"api/brands/{id}");
        if (x is null) return NotFound();

        return FormResult(new BrandFormVm
        {
            Id = x.Id,
            Name = x.Name,
            Slug = x.Slug,
            Logo = x.Logo,
            Position = x.Position,
            IsActive = x.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BrandFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PutAsync<BrandDto>($"api/brands/{id}", ToDto(vm));
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã cập nhật thương hiệu.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được thương hiệu.");
        return FormResult(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/brands/{id}");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa thương hiệu." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export()
    {
        var items = await _api.GetAsync<List<BrandDto>>("api/brands") ?? new();
        return AdminExport.Csv(this, "thuong-hieu",
            new[] { "Thương hiệu", "Slug", "Số sản phẩm", "Thứ tự", "Trạng thái" },
            items.Select(x => new object?[] { x.Name, x.Slug, x.ProductCount, x.Position, x.IsActive ? "Hoạt động" : "Tạm ẩn" }));
    }
}
