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

    private IActionResult FormResult(CouponFormVm vm)
    {
        ViewBag.TypeOptions = TypeOptions;
        ViewBag.StatusOptions = StatusOptions;
        return IsAjax() ? PartialView("_CouponForm", vm) : View(vm);
    }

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
        return FormResult(new CouponFormVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CouponFormVm vm)
    {
        if (!ModelState.IsValid)
        {
            return FormResult(vm);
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
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã tạo coupon.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không tạo được coupon.");
        return FormResult(vm);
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

        return FormResult(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CouponFormVm vm)
    {
        if (!ModelState.IsValid)
        {
            return FormResult(vm);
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
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã cập nhật coupon.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được coupon.");
        return FormResult(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/coupons/{id}");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa coupon." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }


    [HttpGet]
    public async Task<IActionResult> Export()
    {
        var items = await _api.GetAsync<List<CouponDto>>("api/coupons") ?? new();
        string typeLabel(string t) => TypeOptions.FirstOrDefault(o => o.Value == t).Label ?? t;
        string statusLabel(string s) => StatusOptions.FirstOrDefault(o => o.Value == s).Label ?? s;

        return AdminExport.Csv(this, "ma-giam-gia",
            new[] { "Mã", "Mô tả", "Loại", "Giá trị", "Đơn tối thiểu (đ)", "Đã dùng", "Giới hạn lượt", "Hết hạn", "Trạng thái" },
            items.Select(c => new object?[]
            {
                c.Code, c.Description, typeLabel(c.DiscountType), c.DiscountValue, c.MinOrderAmount,
                c.UsedCount, c.UsageLimit, c.ExpiryDate?.ToString("dd/MM/yyyy"), statusLabel(c.Status)
            }));
    }
}
