using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Thanh toán đơn qua ví ZaloPay (môi trường thử): tạo đơn bên ZaloPay và xử lý kết quả.</summary>
public interface IZaloPayService
{
    /// <summary>
    /// Tạo một giao dịch mới và trả đường dẫn sang trang thanh toán ZaloPay. Trả null nếu đơn không tồn tại hoặc người xem
    /// không phải chủ đơn. Đơn không chọn ZaloPay, đã trả tiền, đã hủy, cổng chưa cấu hình hoặc ZaloPay từ chối
    /// → <c>BusinessException</c>.
    /// </summary>
    Task<ZaloPayPaymentUrlDto?> CreatePaymentUrlAsync(string orderCode, OrderViewer viewer);

    /// <summary>
    /// Khách quay về từ ZaloPay: kiểm checksum (key2) rồi <b>hỏi lại ZaloPay</b> (API tra cứu) để biết kết quả thật —
    /// không chỉ tin tham số trên đường dẫn. Dùng được cả khi chạy localhost (không nhận được callback).
    /// </summary>
    Task<ZaloPayResultDto> HandleReturnAsync(IReadOnlyDictionary<string, string?> query);

    /// <summary>ZaloPay gọi khi thanh toán thành công (cần địa chỉ công khai). Kiểm mac (key2), ghi nhận một lần.</summary>
    Task<ZaloPayCallbackResponse> HandleCallbackAsync(ZaloPayCallbackDto callback);
}

/// <summary>Gọi HTTP tới ZaloPay (tách riêng để test thay bằng bản giả).</summary>
public interface IZaloPayGateway
{
    Task<ZaloPayCreateResponse> CreateOrderAsync(IReadOnlyDictionary<string, string> form, CancellationToken ct = default);
    Task<ZaloPayQueryResponse> QueryAsync(IReadOnlyDictionary<string, string> form, CancellationToken ct = default);
}
