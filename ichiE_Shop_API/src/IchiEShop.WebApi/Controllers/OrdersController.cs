using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _service;
    public OrdersController(IOrderService service) => _service = service;

    // Đặt hàng — cho phép khách vãng lai
    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderDto dto)
    {
        var order = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetByCode), new { orderCode = order.OrderCode }, order);
    }

    // Tra cứu đơn theo mã — public (khách tra đơn)
    [HttpGet("{orderCode}")]
    public async Task<ActionResult<OrderDto>> GetByCode(string orderCode)
    {
        var order = await _service.GetByCodeAsync(orderCode);
        return order is null ? NotFound() : Ok(order);
    }

    // Lịch sử đơn của CHÍNH user đăng nhập (object-level)
    [Authorize]
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<OrderSummaryDto>>> GetMine()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();
        return Ok(await _service.GetByUserAsync(userId));
    }

    // Khách tự hủy đơn CỦA CHÍNH MÌNH khi còn Pending (object-level: mã đơn + UserId từ token).
    [Authorize]
    [HttpPut("{orderCode}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OrderDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderDto>> Cancel(string orderCode, [FromBody] CancelOrderDto? dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();
        var cancelled = await _service.CancelByCustomerAsync(orderCode, userId, dto?.Reason);
        return cancelled is null ? NotFound() : Ok(cancelled);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PagedResult<OrderAdminListDto>))]
    public async Task<ActionResult<PagedResult<OrderAdminListDto>>> GetAll([FromQuery] OrderQueryParams query)
        => Ok(await _service.GetPagedAsync(query));

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{orderCode}/status")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OrderDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderDto>> UpdateStatus(string orderCode, [FromBody] UpdateOrderStatusDto dto)
    {
        var updated = await _service.UpdateStatusAsync(orderCode, dto.Status, dto.Note);
        return updated is null ? NotFound() : Ok(updated);
    }
}
