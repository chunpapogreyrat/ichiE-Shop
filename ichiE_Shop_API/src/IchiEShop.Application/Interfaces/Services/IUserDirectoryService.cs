using IchiEShop.Contracts.Identity;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Thông tin lấy từ JWT (đã kiểm chữ ký) của một request.</summary>
public record SessionIdentity(string UserId, string UserName, string? Email, string? FullName, string Role,
    string SecurityStamp, DateTime IssuedAt);

/// <summary>
/// Bản sao tài khoản của Core (bảng UserDirectory) — tài khoản gốc ở Identity service. Xem <c>UserAccount</c>.
/// </summary>
public interface IUserDirectoryService
{
    /// <summary>
    /// Kiểm phiên ở mỗi request có token (C3 — R6, R13): tài khoản bị khóa, hoặc token mang dấu bảo mật CŨ hơn bản sao
    /// (đã đổi mật khẩu / đổi vai trò) → trả lý do từ chối; hợp lệ → null. Tài khoản chưa có trong bản sao (sự kiện chưa
    /// tới) → thêm từ token (token do Identity ký nên đáng tin).
    /// </summary>
    Task<string?> ValidateSessionAsync(SessionIdentity identity);

    /// <summary>Áp sự kiện từ Identity; sự kiện cũ hơn bản đang có (đến trễ / giao lặp) bị bỏ qua.</summary>
    Task ApplyAsync(UserAccountChanged change);
}
