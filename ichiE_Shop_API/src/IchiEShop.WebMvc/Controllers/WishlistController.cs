using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

/// <summary>
/// Cầu nối AJAX cho nút trái tim (.js-wish). Không dùng [Authorize] để khách chưa đăng nhập nhận JSON
/// <c>needLogin</c> thay vì bị chuyển hướng (fetch sẽ đi theo redirect và trả về HTML trang đăng nhập).
/// </summary>
public class WishlistController : Controller
{
    private readonly ApiClient _api;
    public WishlistController(ApiClient api) => _api = api;

    private bool IsLoggedIn => User.Identity?.IsAuthenticated == true;

    [HttpGet]
    public async Task<IActionResult> Ids()
    {
        if (!IsLoggedIn) return Json(new { authenticated = false, ids = Array.Empty<int>() });
        var ids = await _api.GetAsync<List<int>>("api/wishlist/ids") ?? new List<int>();
        return Json(new { authenticated = true, ids });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int productId, bool active)
    {
        if (!IsLoggedIn) return Json(new { success = false, needLogin = true });

        if (active)
        {
            var (ok, _, error) = await _api.PutAsync<object>($"api/wishlist/{productId}", new { });
            if (!ok) return Json(new { success = false, message = error ?? "Không thêm được vào yêu thích." });
        }
        else
        {
            var (ok, error) = await _api.DeleteAsync($"api/wishlist/{productId}");
            if (!ok) return Json(new { success = false, message = error ?? "Không bỏ được khỏi yêu thích." });
        }
        return Json(new { success = true, active });
    }
}
