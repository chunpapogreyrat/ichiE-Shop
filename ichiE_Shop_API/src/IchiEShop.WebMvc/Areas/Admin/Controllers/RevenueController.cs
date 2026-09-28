using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>Báo cáo doanh thu — chỉ Admin. API cũng chặn ở phía server.</summary>
[Authorize(Roles = "Admin")]
public class RevenueController : AdminBaseController
{
    public static readonly int[] MonthOptions = { 3, 6, 12, 24 };

    private readonly ApiClient _api;
    public RevenueController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index(int months = 12)
    {
        if (!MonthOptions.Contains(months)) months = 12;

        var report = await _api.GetAsync<RevenueReportDto>($"api/revenue?months={months}") ?? new RevenueReportDto();
        ViewBag.Months = months;
        ViewBag.MonthOptions = MonthOptions;
        return View(report);
    }


    [HttpGet]
    public async Task<IActionResult> Export(int months = 12)
    {
        if (!MonthOptions.Contains(months)) months = 12;
        var report = await _api.GetAsync<RevenueReportDto>($"api/revenue?months={months}") ?? new RevenueReportDto();

        return AdminExport.Csv(this, "doanh-thu",
            new[] { "Tháng", "Doanh thu (đ)", "Đơn hoàn tất", "Tổng đơn", "Tăng trưởng so với tháng trước (%)" },
            report.Months.AsEnumerable().Reverse().Select(m => new object?[]
            {
                $"{m.Month:00}/{m.Year}", m.Revenue, m.CompletedOrders, m.TotalOrders, m.GrowthPercent
            }));
    }
}
