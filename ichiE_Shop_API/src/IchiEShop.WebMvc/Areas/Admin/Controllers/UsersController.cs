using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Quản lý tài khoản — chỉ Admin (Staff không được cấp/đổi quyền). API cũng chặn ở phía server.</summary>
[Authorize(Roles = "Admin")]
public class UsersController : AdminBaseController
{
    private readonly ApiClient _api;

    public static readonly (string Value, string Label)[] RoleOptions =
    {
        ("Admin", "Quản trị viên"),
        ("Staff", "Nhân viên"),
        ("Customer", "Khách hàng")
    };

    public static readonly (string Value, string Label)[] StatusOptions =
    {
        ("Active", "Hoạt động"),
        ("Locked", "Đã khóa")
    };

    public UsersController(ApiClient api) => _api = api;

    private IActionResult FormResult(UserFormVm vm)
    {
        ViewBag.RoleOptions = RoleOptions;
        ViewBag.StatusOptions = StatusOptions;
        return IsAjax() ? PartialView("_UserForm", vm) : View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? search = null, string? role = null, string? status = null)
    {
        var qs = $"api/users?page={page}&pageSize=20";
        if (!string.IsNullOrWhiteSpace(search)) qs += $"&search={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(role)) qs += $"&role={Uri.EscapeDataString(role)}";
        if (!string.IsNullOrWhiteSpace(status)) qs += $"&status={Uri.EscapeDataString(status)}";

        var paged = await _api.GetAsync<PagedResult<UserAdminDto>>(qs) ?? new();
        ViewBag.Search = search;
        ViewBag.Role = role;
        ViewBag.Status = status;
        ViewBag.RoleOptions = RoleOptions;
        ViewBag.StatusOptions = StatusOptions;
        return View(paged);
    }

    [HttpGet]
    public IActionResult Create() => FormResult(new UserFormVm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormVm vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Email))
            ModelState.AddModelError(nameof(vm.Email), "Email là bắt buộc.");
        if (string.IsNullOrWhiteSpace(vm.Password))
            ModelState.AddModelError(nameof(vm.Password), "Mật khẩu là bắt buộc.");
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PostAsync<UserAdminDto>("api/users", new CreateUserDto
        {
            FullName = vm.FullName,
            Email = vm.Email!,
            Phone = vm.Phone,
            Password = vm.Password!,
            Role = vm.Role,
            Status = vm.Status
        });
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã tạo tài khoản.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không tạo được tài khoản.");
        return FormResult(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var u = await _api.GetAsync<UserAdminDto>($"api/users/{Uri.EscapeDataString(id)}");
        if (u is null) return NotFound();

        return FormResult(new UserFormVm
        {
            Id = u.Id,
            FullName = u.FullName ?? string.Empty,
            Email = u.Email,
            Phone = u.Phone,
            Role = u.Role,
            Status = u.Status
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, UserFormVm vm)
    {
        if (!ModelState.IsValid) return FormResult(vm);

        var (ok, _, error) = await _api.PutAsync<UserAdminDto>($"api/users/{Uri.EscapeDataString(id)}", new UpdateUserDto
        {
            FullName = vm.FullName,
            Phone = vm.Phone,
            Role = vm.Role,
            Status = vm.Status
        });
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã cập nhật tài khoản.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được tài khoản.");
        return FormResult(vm);
    }


    [HttpGet]
    public async Task<IActionResult> Export(string? search = null, string? role = null, string? status = null)
    {
        var items = await AdminExport.FetchAllAsync<UserAdminDto>(_api,
            AdminExport.Url("api/users", ("search", search), ("role", role), ("status", status)));
        string roleLabel(string r) => RoleOptions.FirstOrDefault(o => o.Value == r).Label ?? r;
        string statusLabel(string s) => StatusOptions.FirstOrDefault(o => o.Value == s).Label ?? s;

        return AdminExport.Csv(this, "tai-khoan",
            new[] { "Họ tên", "Tên đăng nhập", "Email", "Số điện thoại", "Vai trò", "Trạng thái", "Ngày tạo" },
            items.Select(u => new object?[]
            {
                u.FullName, u.UserName, u.Email, u.Phone, roleLabel(u.Role), statusLabel(u.Status), IchiEShop.WebMvc.Helpers.VnTime.ToVn(u.CreatedAt)
            }));
    }
}
