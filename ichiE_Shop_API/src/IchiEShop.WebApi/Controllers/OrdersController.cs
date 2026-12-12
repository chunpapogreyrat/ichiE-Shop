using System.Security.Claims;
using IchiEShop.Application.DTOs;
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
        // UserId LUÔN lấy từ token (null nếu khách vãng lai) — không tin giá trị client gửi lên,
        // nếu không ai cũng có thể gắn đơn giả vào lịch sử/quyền hủy đơn của người khác.
        dto.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var order = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetByCode), new { orderCode = order.OrderCode }, order);
    }

    // Tra cứu đơn theo mã. Đơn chứa tên/SĐT/địa chỉ khách nên KHÔNG mở công khai chỉ bằng mã:
    // Admin/Staff xem mọi đơn; khách đăng nhập xem đơn của mình; khách vãng lai phải kèm ?phone= đúng SĐT người nhận.
    // Không đủ quyền → 404 (giống như đơn không tồn tại) để không lộ mã đơn nào có thật.
    [HttpGet("{orderCode}")]
    public async Task<ActionResult<OrderDto>> GetByCode(string orderCode, [FromQuery] string? phone = null)
    {
        var viewer = new OrderViewer(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            User.IsInRole("Admin") || User.IsInRole("Staff"),
            phone);
        var order = await _service.GetByCodeAsync(orderCode, viewer);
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
        var updated = await _service.UpdateStatusAsync(orderCode, dto.Status, dto.Note, ActorName());
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Xác nhận đã nhận tiền của đơn (R8) — ghi lịch sử kèm người xác nhận.</summary>
    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{orderCode}/payment")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OrderDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderDto>> ConfirmPayment(string orderCode, [FromBody] ConfirmPaymentDto? dto)
    {
        var updated = await _service.ConfirmPaymentAsync(orderCode, dto?.Note, ActorName());
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Ghi nhận đã hoàn tiền cho đơn đã hủy (không tự chuyển tiền) — ghi chú bắt buộc, kèm người thao tác.</summary>
    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{orderCode}/refund")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OrderDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderDto>> MarkRefunded(string orderCode, [FromBody] RefundOrderDto dto)
    {
        var updated = await _service.MarkRefundedAsync(orderCode, dto.Note, ActorName());
        return updated is null ? NotFound() : Ok(updated);
    }

    // Tên người thao tác ghi vào lịch sử đơn (R7): họ tên (hoặc tên đăng nhập) + vai trò, lấy từ token — không tin client.
    private string ActorName()
    {
        var name = User.FindFirstValue("fullName");
        if (string.IsNullOrWhiteSpace(name)) name = User.Identity?.Name;
        var role = User.IsInRole("Admin") ? "Admin" : User.IsInRole("Staff") ? "Staff" : null;
        return role is null ? (name ?? "Không rõ") : $"{name} ({role})";
    }
}
