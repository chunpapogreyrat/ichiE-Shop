using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Quản lý trang tĩnh — chính sách, điều khoản, hướng dẫn (CNPM FR-12). Thiết kế chưa có trang này nên ghép
/// đúng khuôn trang Thương hiệu (bảng + modal CRUD). Lưu xong xóa cache chân trang để link mới hiện ngay.</summary>
public class StaticPagesController : AdminBaseController
{
    private readonly ApiClient _api;
    private readonly NavDataService _nav;

    public StaticPagesController(ApiClient api, NavDataService nav)
    {
        _api = api;
        _nav = nav;
    }

    private IActionResult FormResult(StaticPageFormVm vm)
        => IsAjax() ? PartialView("_StaticPageForm", vm) : View(vm);

    private static SaveStaticPageDto ToDto(StaticPageFormVm vm) => new()
    {
        Title = vm.Title,
        Slug = vm.Slug,
        Summary = vm.Summary,
        Content = vm.Content,
        ShowInFooter = vm.ShowInFooter,
        IsPublished = vm.IsPublished,
        Position = vm.Position
    };

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var list = await _api.GetAsync<List<StaticPageDto>>("api/pages/admin") ?? new();
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => FormResult(new StaticPageFormVm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StaticPageFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PostAsync<StaticPageDto>("api/pages", ToDto(vm));
        if (ok)
        {
            _nav.InvalidateFooterPages();
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã tạo trang.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không tạo được trang.");
        return FormResult(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var x = await _api.GetAsync<StaticPageDto>($"api/pages/admin/{id}");
        if (x is null) return NotFound();

        return FormResult(new StaticPageFormVm
        {
            Id = x.Id,
            Title = x.Title,
            Slug = x.Slug,
            Summary = x.Summary,
            Content = x.Content,
            ShowInFooter = x.ShowInFooter,
            IsPublished = x.IsPublished,
            Position = x.Position
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StaticPageFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PutAsync<StaticPageDto>($"api/pages/{id}", ToDto(vm));
        if (ok)
        {
            _nav.InvalidateFooterPages();
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã cập nhật trang.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được trang.");
        return FormResult(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/pages/{id}");
        if (ok) _nav.InvalidateFooterPages();
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa trang." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }
}
