using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

/// <summary>Body của PUT api/orders/{code}/refund — ghi nhận shop đã trả lại tiền cho đơn đã hủy.</summary>
public class RefundOrderDto
{
    /// <summary>Bắt buộc: trả bằng cách nào, mã giao dịch nào — để đối chiếu về sau.</summary>
    [Required(ErrorMessage = "Nhập mã giao dịch hoặc cách hoàn tiền.")]
    [StringLength(300, ErrorMessage = "Ghi chú không quá 300 ký tự.")]
    public string Note { get; set; } = string.Empty;
}
