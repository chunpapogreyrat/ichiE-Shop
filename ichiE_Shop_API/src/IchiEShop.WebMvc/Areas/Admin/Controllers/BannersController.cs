using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Quản trị banner trang chủ (Sprint B5). Thiết kế tĩnh chưa có trang riêng cho mục này — ghép từ
/// `.admin-table` (danh sách) + modal CRUD + `.admin-upload` (đúng những class đã có sẵn trong admin.css).</summary>
public class BannersController : AdminBaseController
{
    private readonly ApiClient _api;
    public BannersController(ApiClient api) => _api = api;

    private IActionResult FormResult(BannerFormVm vm) => IsAjax() ? PartialView("_BannerForm", vm) : View(vm);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var list = await _api.GetAsync<List<BannerDto>>("api/banners/all") ?? new();
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => FormResult(new BannerFormVm { Position = 0, IsActive = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BannerFormVm vm)
    {
        if (vm.File is null || vm.File.Length == 0)
            ModelState.AddModelError(nameof(vm.File), "Vui lòng chọn ảnh banner.");
        if (!ModelState.IsValid) return FormResult(vm);

        var fields = new Dictionary<string, string?>
        {
            ["alt"] = vm.Alt,
            ["linkUrl"] = vm.LinkUrl,
            ["position"] = vm.Position.ToString(),
            ["isActive"] = vm.IsActive.ToString()
        };
        var (ok, _, error) = await _api.PostFileAsync<BannerDto>("api/banners", vm.File!, fields);
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã thêm banner.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không thêm được banner.");
        return FormResult(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var b = await _api.GetAsync<BannerDto>($"api/banners/{id}");
        if (b is null) return NotFound();

        return FormResult(new BannerFormVm
        {
            Id = b.Id,
            Alt = b.Alt,
            LinkUrl = b.LinkUrl,
            Position = b.Position,
            IsActive = b.IsActive,
            CurrentImageUrl = b.ImageUrl
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BannerFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var fields = new Dictionary<string, string?>
        {
            ["alt"] = vm.Alt,
            ["linkUrl"] = vm.LinkUrl,
            ["position"] = vm.Position.ToString(),
            ["isActive"] = vm.IsActive.ToString()
        };
        var (ok, _, error) = await _api.PutFileAsync<BannerDto>($"api/banners/{id}", vm.File, fields);
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã cập nhật banner.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được banner.");
        return FormResult(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/banners/{id}");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa banner." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }
}
