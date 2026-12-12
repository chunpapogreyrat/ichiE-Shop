namespace IchiEShop.Application.DTOs;

public class OrderQueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    /// <summary>Trạng thái đơn, hoặc <c>NeedsRefund</c> (đã hủy, đã nhận tiền, chưa hoàn) / <c>Refunded</c> (đã hoàn tiền).</summary>
    public string? Status { get; set; }
    public string? Search { get; set; }
}
