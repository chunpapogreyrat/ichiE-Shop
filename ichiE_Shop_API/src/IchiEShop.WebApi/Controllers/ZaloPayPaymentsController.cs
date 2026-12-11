using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>
/// Thanh toán qua ví ZaloPay (môi trường thử). Ba điểm vào: tạo đơn ZaloPay (Web MVC gọi), trang quay về (Web MVC chuyển
/// nguyên query sang) và callback (máy chủ ZaloPay gọi khi thanh toán thành công — cần địa chỉ công khai).
/// </summary>
[ApiController]
[Route("api/payments/zalopay")]
public class ZaloPayPaymentsController : ControllerBase
{
    private readonly IZaloPayService _zaloPay;
    public ZaloPayPaymentsController(IZaloPayService zaloPay) => _zaloPay = zaloPay;

    /// <summary>Tạo đường dẫn thanh toán ZaloPay cho đơn. Quyền như xem đơn; không đủ quyền → 404.</summary>
    [HttpPost("{orderCode}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ZaloPayPaymentUrlDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ZaloPayPaymentUrlDto>> Create(string orderCode, [FromBody] CreateZaloPayPaymentDto? dto)
    {
        var viewer = new OrderViewer(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            User.IsInRole("Admin") || User.IsInRole("Staff"),
            dto?.Phone);
        var result = await _zaloPay.CreatePaymentUrlAsync(orderCode, viewer);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Kiểm checksum trang quay về rồi hỏi lại ZaloPay kết quả thật và cập nhật đơn.</summary>
    [HttpGet("return")]
    public async Task<ActionResult<ZaloPayResultDto>> Return() =>
        Ok(await _zaloPay.HandleReturnAsync(Request.Query.ToDictionary(q => q.Key, q => (string?)q.Value.ToString(), StringComparer.Ordinal)));

    /// <summary>
    /// Callback của ZaloPay. Trả đúng JSON <c>{"return_code":..,"return_message":".."}</c> — JsonResult để
    /// ApiResponseWrapperFilter không bọc thêm {success, data}.
    /// </summary>
    [HttpPost("callback")]
    public async Task<IActionResult> Callback([FromBody] ZaloPayCallbackDto? dto) =>
        new JsonResult(await _zaloPay.HandleCallbackAsync(dto ?? new ZaloPayCallbackDto()));

    /// <summary>
    /// Cùng xử lý callback nhưng trả kèm phong bì {success, data} — để Web MVC (địa chỉ công khai duy nhất khi mở qua Cloudflare
    /// Tunnel) chuyển callback vào đây bằng ApiClient rồi tự trả JSON ZaloPay chờ.
    /// </summary>
    [HttpPost("callback/relay")]
    public async Task<ActionResult<ZaloPayCallbackResponse>> CallbackRelay([FromBody] ZaloPayCallbackDto? dto) =>
        Ok(await _zaloPay.HandleCallbackAsync(dto ?? new ZaloPayCallbackDto()));
}
