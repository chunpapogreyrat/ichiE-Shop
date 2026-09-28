using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Số liệu Dashboard & chuông thông báo của khu quản trị (Admin/Staff). Doanh thu chỉ trả cho Admin.</summary>
[Authorize(Roles = "Admin,Staff")]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _service;
    public DashboardController(IDashboardService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary()
        => Ok(await _service.GetSummaryAsync(includeRevenue: User.IsInRole("Admin")));

    [HttpGet("notifications")]
    public async Task<ActionResult<NotificationSummaryDto>> GetNotifications()
        => Ok(await _service.GetNotificationsAsync());
}
