using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class DashboardController : AdminBaseController
{
    private readonly ApiClient _api;
    public DashboardController(ApiClient api) => _api = api;

    public async Task<IActionResult> Index()
    {
        // Một lời gọi duy nhất; API tự ẩn doanh thu (null) nếu người xem là Staff.
        var summary = await _api.GetAsync<DashboardSummaryDto>("api/dashboard") ?? new DashboardSummaryDto();
        return View(summary);
    }
}
