using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class CategoriesController : AdminBaseController
{
    private readonly ApiClient _api;
    public CategoriesController(ApiClient api) => _api = api;

    private IActionResult FormResult(CategoryFormVm vm)
        => IsAjax() ? PartialView("_CategoryForm", vm) : View(vm);

    private static SaveCategoryDto ToDto(CategoryFormVm vm) => new()
    {
        Title = vm.Title,
        Slug = vm.Slug,
        Code = vm.Code,
        Icon = vm.Icon,
        Description = vm.Description,
        Position = vm.Position,
        IsActive = vm.IsActive
    };

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var list = await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new();
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => FormResult(new CategoryFormVm { Position = 0, IsActive = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PostAsync<CategoryDto>("api/categories", ToDto(vm));
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã tạo danh mục.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không tạo được danh mục.");
        return FormResult(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _api.GetAsync<CategoryDto>($"api/categories/{id}");
        if (c is null) return NotFound();

        return FormResult(new CategoryFormVm
        {
            Id = c.Id,
            Title = c.Title,
            Slug = c.Slug,
            Code = c.Code,
            Icon = c.Icon,
            Description = c.Description,
            Position = c.Position,
            IsActive = c.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PutAsync<CategoryDto>($"api/categories/{id}", ToDto(vm));
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã cập nhật danh mục.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được danh mục.");
        return FormResult(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/categories/{id}");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa danh mục." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }


    [HttpGet]
    public async Task<IActionResult> Export()
    {
        var items = await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new();

        return AdminExport.Csv(this, "danh-muc",
            new[] { "Danh mục", "Slug", "Mã", "Số sản phẩm", "Thứ tự", "Trạng thái", "Mô tả" },
            items.Select(c => new object?[]
            {
                c.Title, c.Slug, c.Code, c.ProductCount, c.Position, c.IsActive ? "Hoạt động" : "Tạm ẩn", c.Description
            }));
    }
}
