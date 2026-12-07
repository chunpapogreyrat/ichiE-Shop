using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Thanh toán đơn qua cổng VNPay (môi trường thử): tạo đường dẫn thanh toán và xử lý kết quả cổng báo về.</summary>
public interface IVnPayService
{
    /// <summary>
    /// Tạo một giao dịch mới và trả đường dẫn sang trang thanh toán VNPay. Trả null nếu đơn không tồn tại hoặc người xem không
    /// phải chủ đơn (giống <c>GET api/orders/{code}</c>). Đơn không thanh toán VNPay, đã trả tiền, đã hủy hoặc cổng chưa cấu hình
    /// → <c>BusinessException</c>.
    /// </summary>
    Task<VnPayPaymentUrlDto?> CreatePaymentUrlAsync(string orderCode, OrderViewer viewer, string? clientIp);

    /// <summary>
    /// Xử lý tham số VNPay gửi về — dùng chung cho IPN (máy chủ VNPay gọi) và trang quay về (trình duyệt khách). Chỉ tin dữ liệu
    /// có chữ ký đúng; xử lý trùng không ghi lại hai lần.
    /// </summary>
    Task<VnPayResultDto> HandleCallbackAsync(IReadOnlyDictionary<string, string?> query);
}
