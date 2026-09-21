using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class CouponsController : AdminBaseController
{
    private readonly ApiClient _api;

    public static readonly (string Value, string Label)[] TypeOptions =
    {
        ("Amount", "Số tiền (₫)"),
        ("Percent", "Phần trăm (%)")
    };

    public static readonly (string Value, string Label)[] StatusOptions =
    {
        ("Active", "Đang chạy"),
        ("Paused", "Tạm dừng")
    };

    public CouponsController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var list = await _api.GetAsync<List<CouponDto>>("api/coupons") ?? new();
        ViewBag.TypeOptions = TypeOptions;
        ViewBag.StatusOptions = StatusOptions;
        return View(list);
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.TypeOptions = TypeOptions;
        ViewBag.StatusOptions = StatusOptions;
        return View(new CouponFormVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CouponFormVm vm)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.TypeOptions = TypeOptions;
            ViewBag.StatusOptions = StatusOptions;
            return View(vm);
        }

        var dto = new CreateCouponDto
        {
            Code = vm.Code,
            Description = vm.Description,
            DiscountType = vm.DiscountType,
            DiscountValue = vm.DiscountValue,
            MinOrderAmount = vm.MinOrderAmount,
            UsageLimit = vm.UsageLimit,
            ExpiryDate = vm.ExpiryDate,
            Status = vm.Status
        };

        var (ok, _, error) = await _api.PostAsync<CouponDto>("api/coupons", dto);
        if (ok)
        {
            TempData["Success"] = "Đã tạo coupon.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không tạo được coupon.");
        ViewBag.TypeOptions = TypeOptions;
        ViewBag.StatusOptions = StatusOptions;
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _api.GetAsync<CouponDto>($"api/coupons/{id}");
        if (c is null) return NotFound();

        var vm = new CouponFormVm
        {
            Id = c.Id,
            Code = c.Code,
            Description = c.Description,
            DiscountType = c.DiscountType,
            DiscountValue = c.DiscountValue,
            MinOrderAmount = c.MinOrderAmount,
            UsageLimit = c.UsageLimit,
            ExpiryDate = c.ExpiryDate,
            Status = c.Status,
            UsedCount = c.UsedCount
        };

        ViewBag.TypeOptions = TypeOptions;
        ViewBag.StatusOptions = StatusOptions;
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CouponFormVm vm)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.TypeOptions = TypeOptions;
            ViewBag.StatusOptions = StatusOptions;
            return View(vm);
        }

        var dto = new UpdateCouponDto
        {
            Code = vm.Code,
            Description = vm.Description,
            DiscountType = vm.DiscountType,
            DiscountValue = vm.DiscountValue,
            MinOrderAmount = vm.MinOrderAmount,
            UsageLimit = vm.UsageLimit,
            ExpiryDate = vm.ExpiryDate,
            Status = vm.Status
        };

        var (ok, _, error) = await _api.PutAsync<CouponDto>($"api/coupons/{id}", dto);
        if (ok)
        {
            TempData["Success"] = "Đã cập nhật coupon.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được coupon.");
        ViewBag.TypeOptions = TypeOptions;
        ViewBag.StatusOptions = StatusOptions;
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/coupons/{id}");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa coupon." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }
}
