using System.Security.Claims;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

/// <summary>
/// Chuyển khoản ngân hàng tự xác nhận qua SePay: thông tin mã VietQR của đơn và kiểm tra tiền đã về chưa. Quyền như xem đơn
/// (chủ đơn, nhân viên, hoặc khách vãng lai kèm đúng SĐT người nhận); không đủ quyền / đơn không chọn chuyển khoản → 404.
/// </summary>
[ApiController]
[Route("api/payments/bank-transfer")]
public class BankTransferController : ControllerBase
{
    private readonly ISePayService _sePay;
    public BankTransferController(ISePayService sePay) => _sePay = sePay;

    private OrderViewer Viewer(BankTransferRequestDto? dto) => new(
        User.FindFirstValue(ClaimTypes.NameIdentifier),
        User.IsInRole("Admin") || User.IsInRole("Staff"),
        dto?.Phone);

    /// <summary>Thông tin chuyển khoản (ngân hàng, số tài khoản, số tiền, nội dung, ảnh QR) + đã thanh toán chưa.</summary>
    [HttpPost("{orderCode}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BankTransferInfoDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankTransferInfoDto>> Info(string orderCode, [FromBody] BankTransferRequestDto? dto)
    {
        var info = await _sePay.GetInfoAsync(orderCode, Viewer(dto));
        return info is null ? NotFound() : Ok(info);
    }

    /// <summary>Hỏi SePay ngay xem tiền của đơn đã về chưa (trang thành công gọi vài giây một lần), rồi trả thông tin mới.</summary>
    [HttpPost("{orderCode}/check")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BankTransferInfoDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankTransferInfoDto>> Check(string orderCode, [FromBody] BankTransferRequestDto? dto)
    {
        var info = await _sePay.CheckAsync(orderCode, Viewer(dto));
        return info is null ? NotFound() : Ok(info);
    }
}
