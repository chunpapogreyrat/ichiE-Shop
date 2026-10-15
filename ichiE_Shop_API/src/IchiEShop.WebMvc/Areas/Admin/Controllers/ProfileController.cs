using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Hồ sơ của chính tài khoản đang đăng nhập (Admin hoặc Staff).</summary>
public class ProfileController : AdminBaseController
{
    public static readonly (string Value, string Label)[] RoleLabels =
    {
        ("Admin", "Quản trị viên"),
        ("Staff", "Nhân viên")
    };

    private readonly ApiClient _api;
    public ProfileController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var me = await _api.GetAsync<AuthResponseDto>("api/auth/me");
        if (me is null) return RedirectToAction("Index", "Login");

        var role = me.Roles.FirstOrDefault(r => RoleLabels.Any(x => x.Value == r)) ?? me.Roles.FirstOrDefault() ?? "";
        ViewBag.RoleLabel = RoleLabels.FirstOrDefault(x => x.Value == role).Label ?? role;
        return View(me);
    }

    // ── Sửa hồ sơ (modal) ──

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        if (!IsAjax()) return RedirectToAction(nameof(Index));
        var me = await _api.GetAsync<AuthResponseDto>("api/auth/me");
        if (me is null) return Unauthorized();
        return PartialView("_ProfileForm", new AdminProfileEditVm { FullName = me.FullName ?? string.Empty, Phone = me.Phone });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AdminProfileEditVm vm)
    {
        if (!ModelState.IsValid) return PartialView("_ProfileForm", vm);

        // PUT api/auth/me ghi đè cả ngày sinh/giới tính → phải gửi lại giá trị hiện có, không để bị xóa.
        var me = await _api.GetAsync<AuthResponseDto>("api/auth/me");
        if (me is null) return Unauthorized();

        var (ok, _, error) = await _api.PutAsync<AuthResponseDto>("api/auth/me", new
        {
            fullName = vm.FullName,
            phone = vm.Phone,
            dateOfBirth = me.DateOfBirth,
            gender = me.Gender
        });
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được hồ sơ.");
            return PartialView("_ProfileForm", vm);
        }

        TempData["Success"] = "Đã cập nhật hồ sơ.";
        return Json(new { success = true });
    }

    // ── Đổi mật khẩu (modal) ──

    [HttpGet]
    public IActionResult Password()
        => IsAjax() ? PartialView("_PasswordForm", new ChangePasswordVm()) : RedirectToAction(nameof(Index));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Password(ChangePasswordVm vm, [FromServices] CookieSignInService signIn)
    {
        if (!ModelState.IsValid) return PartialView("_PasswordForm", new ChangePasswordVm());

        var (ok, auth, error) = await _api.PostAsync<AuthResponseDto>("api/auth/change-password", new
        {
            currentPassword = vm.CurrentPassword,
            newPassword = vm.NewPassword
        });
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, error ?? "Đổi mật khẩu thất bại.");
            return PartialView("_PasswordForm", new ChangePasswordVm());
        }

        if (auth?.Token is not null) await signIn.SignInAsync(auth);   // token cũ đã bị vô hiệu (đổi security stamp) → nạp token mới
        TempData["Success"] = "Đã đổi mật khẩu.";
        return Json(new { success = true });
    }
}
