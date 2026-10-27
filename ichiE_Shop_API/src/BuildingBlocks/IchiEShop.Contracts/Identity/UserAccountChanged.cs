namespace IchiEShop.Contracts.Identity;

/// <summary>
/// Identity service phát mỗi khi một tài khoản được tạo hoặc thay đổi (đăng ký, sửa hồ sơ, đổi/đặt lại mật khẩu, admin
/// đổi vai trò/khóa). Mang <b>toàn bộ</b> trạng thái cần thiết (event-carried state transfer) chứ không chỉ "có gì đó đổi":
/// service nhận (Core) cập nhật bản sao <c>UserDirectory</c> của mình mà không phải gọi ngược Identity.
/// Sự kiện có thể đến trễ hoặc lặp lại → bên nhận chỉ áp khi <see cref="ChangedAt"/> mới hơn bản đang có.
/// </summary>
public record UserAccountChanged
{
    public required string UserId { get; init; }
    public required string UserName { get; init; }
    public string? Email { get; init; }
    public string? FullName { get; init; }
    public string? Phone { get; init; }

    /// <summary>Admin / Staff / Warehouse / Customer.</summary>
    public required string Role { get; init; }

    /// <summary>Active / Locked.</summary>
    public required string Status { get; init; }

    /// <summary>Dấu bảo mật hiện tại — token mang dấu khác (cũ hơn) bị từ chối.</summary>
    public required string SecurityStamp { get; init; }

    /// <summary>Lúc dấu bảo mật đổi lần cuối (UTC) — để phân biệt token cũ bị thu hồi với token mới mà bản sao chưa kịp biết.</summary>
    public DateTime SecurityStampChangedAt { get; init; }

    public DateTime CreatedAt { get; init; }

    /// <summary>Thời điểm thay đổi (UTC) — thứ tự áp dụng sự kiện.</summary>
    public DateTime ChangedAt { get; init; }
}
