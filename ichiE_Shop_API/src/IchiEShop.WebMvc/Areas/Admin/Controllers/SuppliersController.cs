using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class SuppliersController : AdminBaseController
{
    private readonly ApiClient _api;

    // Giá trị lưu DB = nhãn hiển thị (khớp SupplierService.AllowedStatuses).
    public static readonly string[] StatusOptions = { "Đối tác chính", "Đang nhập", "Pre-order", "Tạm dừng" };

    public SuppliersController(ApiClient api) => _api = api;

    private IActionResult FormResult(SupplierFormVm vm)
    {
        ViewBag.StatusOptions = StatusOptions;
        return IsAjax() ? PartialView("_SupplierForm", vm) : View(vm);
    }

    private static SaveSupplierDto ToDto(SupplierFormVm vm) => new()
    {
        Name = vm.Name,
        ContactGroup = vm.ContactGroup,
        Address = vm.Address,
        Email = vm.Email,
        Phone = vm.Phone,
        Country = vm.Country,
        ContractExpiry = vm.ContractExpiry,
        Status = vm.Status
    };

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var list = await _api.GetAsync<List<SupplierDto>>("api/suppliers") ?? new();
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => FormResult(new SupplierFormVm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SupplierFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PostAsync<SupplierDto>("api/suppliers", ToDto(vm));
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã thêm nhà cung cấp.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không thêm được nhà cung cấp.");
        return FormResult(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var s = await _api.GetAsync<SupplierDto>($"api/suppliers/{id}");
        if (s is null) return NotFound();

        return FormResult(new SupplierFormVm
        {
            Id = s.Id,
            Name = s.Name,
            ContactGroup = s.ContactGroup,
            Address = s.Address,
            Email = s.Email,
            Phone = s.Phone,
            Country = s.Country,
            ContractExpiry = s.ContractExpiry,
            Status = s.Status
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SupplierFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PutAsync<SupplierDto>($"api/suppliers/{id}", ToDto(vm));
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã cập nhật nhà cung cấp.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được nhà cung cấp.");
        return FormResult(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/suppliers/{id}");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa nhà cung cấp." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }


    [HttpGet]
    public async Task<IActionResult> Export()
    {
        var items = await _api.GetAsync<List<SupplierDto>>("api/suppliers") ?? new();

        return AdminExport.Csv(this, "nha-phan-phoi",
            new[] { "Nhà phân phối", "Nhóm hàng", "Email", "Số điện thoại", "Quốc gia", "Hạn hợp đồng", "Trạng thái", "Địa chỉ" },
            items.Select(s => new object?[]
            {
                s.Name, s.ContactGroup, s.Email, s.Phone, s.Country, s.ContractExpiry?.ToString("dd/MM/yyyy"), s.Status, s.Address
            }));
    }
}
