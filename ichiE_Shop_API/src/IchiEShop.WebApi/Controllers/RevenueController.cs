using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Báo cáo doanh thu — chỉ Admin (Staff không xem số liệu kinh doanh tổng hợp).</summary>
[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/[controller]")]
public class RevenueController : ControllerBase
{
    private readonly IRevenueService _service;
    public RevenueController(IRevenueService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<RevenueReportDto>> Get([FromQuery] int months = 12)
        => Ok(await _service.GetReportAsync(months));
}
