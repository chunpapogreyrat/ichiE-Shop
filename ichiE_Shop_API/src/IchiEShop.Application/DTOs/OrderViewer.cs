namespace IchiEShop.Application.DTOs;

/// <summary>
/// Ai đang xem đơn: dùng để quyết định có được trả về chi tiết đơn (tên, SĐT, địa chỉ khách) hay không.
/// Được xem khi: là Admin/Staff, HOẶC là chủ đơn (UserId khớp token), HOẶC khách vãng lai nhập đúng SĐT người nhận.
/// </summary>
/// <param name="UserId">Id người dùng từ token; null nếu chưa đăng nhập.</param>
/// <param name="IsStaff">Role Admin/Staff.</param>
/// <param name="Phone">SĐT người nhận do khách vãng lai cung cấp để xác minh.</param>
public sealed record OrderViewer(string? UserId, bool IsStaff, string? Phone = null);
