using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

/// <summary>Body (tùy chọn) của PUT api/orders/{code}/payment — ghi chú khi xác nhận thanh toán (vd mã giao dịch chuyển khoản).</summary>
public class ConfirmPaymentDto
{
    [StringLength(300, ErrorMessage = "Ghi chú không quá 300 ký tự.")]
    public string? Note { get; set; }
}
