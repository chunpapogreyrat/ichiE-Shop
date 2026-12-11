using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>
/// Tự xác nhận đơn "Chuyển khoản ngân hàng" qua SePay: hiện mã VietQR (nội dung = mã đơn), đối chiếu giao dịch tiền vào
/// tài khoản shop rồi đánh dấu đơn đã thanh toán.
/// </summary>
public interface ISePayService
{
    /// <summary>Thông tin chuyển khoản của đơn; null nếu không có đơn / người xem không phải chủ đơn / đơn không chọn BANK.</summary>
    Task<BankTransferInfoDto?> GetInfoAsync(string orderCode, OrderViewer viewer);

    /// <summary>Hỏi SePay ngay các giao dịch có mã đơn này rồi trả thông tin mới nhất (trang thành công gọi định kỳ).</summary>
    Task<BankTransferInfoDto?> CheckAsync(string orderCode, OrderViewer viewer);

    /// <summary>Quét giao dịch tiền vào gần đây (dịch vụ nền gọi định kỳ). Trả số đơn vừa được xác nhận.</summary>
    Task<int> PollRecentAsync(CancellationToken ct = default);

    /// <summary>Ghi nhận một giao dịch tiền vào (dùng chung cho quét và hỏi theo đơn). Trùng thì bỏ qua.</summary>
    Task<bool> ApplyAsync(SePayTransaction transaction);
}

/// <summary>Gọi HTTP tới SePay API v2 (tách riêng để test thay bằng bản giả).</summary>
public interface ISePayGateway
{
    /// <summary>Giao dịch tiền vào, cũ trước mới sau. <paramref name="search"/> lọc theo nội dung/mã tham chiếu.</summary>
    Task<IReadOnlyList<SePayTransaction>> ListIncomingAsync(string? search, DateTime fromUtc, CancellationToken ct = default);
}
