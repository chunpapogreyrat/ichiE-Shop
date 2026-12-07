using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>
/// Thanh toán trực tuyến qua cổng VNPay (môi trường thử). Ba điểm vào:
/// tạo đường dẫn thanh toán cho đơn (Web MVC gọi), trang quay về và IPN (cả hai mang dữ liệu VNPay đã ký).
/// </summary>
[ApiController]
[Route("api/payments/vnpay")]
public class PaymentsController : ControllerBase
{
    private readonly IVnPayService _vnPay;
    public PaymentsController(IVnPayService vnPay) => _vnPay = vnPay;

    /// <summary>
    /// Tạo đường dẫn sang trang thanh toán VNPay cho đơn. Quyền như xem đơn: chủ đơn (token), nhân viên, hoặc khách vãng lai
    /// kèm đúng SĐT người nhận; không đủ quyền → 404.
    /// </summary>
    [HttpPost("{orderCode}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(VnPayPaymentUrlDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<VnPayPaymentUrlDto>> Create(string orderCode, [FromBody] CreateVnPayPaymentDto? dto)
    {
        var viewer = new OrderViewer(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            User.IsInRole("Admin") || User.IsInRole("Staff"),
            dto?.Phone);
        var result = await _vnPay.CreatePaymentUrlAsync(orderCode, viewer, dto?.ClientIp);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Web MVC chuyển nguyên query của trang quay về sang đây để kiểm chữ ký và cập nhật đơn.</summary>
    [HttpGet("return")]
    public async Task<ActionResult<VnPayResultDto>> Return() => Ok(await _vnPay.HandleCallbackAsync(QueryParams()));

    /// <summary>
    /// IPN — máy chủ VNPay gọi để báo kết quả. Trả đúng JSON <c>{"RspCode":"..","Message":".."}</c> theo đặc tả VNPay.
    /// Máy cá nhân không nhận được IPN (VNPay không gọi vào localhost) — xem docs/trien-khai.md mục VNPay.
    /// </summary>
    [HttpGet("ipn")]
    public async Task<IActionResult> Ipn()
    {
        var r = await _vnPay.HandleCallbackAsync(QueryParams());
        // JsonResult (không phải ObjectResult) để ApiResponseWrapperFilter không bọc thêm {success, data} — VNPay đọc đúng 2 khóa này.
        return new JsonResult(new VnPayIpnResponse { RspCode = r.RspCode, Message = r.Message });
    }

    private Dictionary<string, string?> QueryParams() =>
        Request.Query.ToDictionary(q => q.Key, q => (string?)q.Value.ToString(), StringComparer.Ordinal);
}
