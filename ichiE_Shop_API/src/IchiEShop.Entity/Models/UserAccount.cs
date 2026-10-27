namespace IchiEShop.Entity.Models;

/// <summary>
/// Bản sao CHỈ-ĐỌC của tài khoản (bảng <c>UserDirectory</c>) — dữ liệu gốc nằm ở Identity service (microservice G2).
/// Core không sửa tài khoản; bản sao được cập nhật bằng sự kiện <c>UserAccountChanged</c> qua RabbitMQ, và tự thêm khi
/// Core gặp token hợp lệ của một tài khoản chưa có (sự kiện chưa kịp tới). Dùng để: kiểm phiên (khóa / dấu bảo mật),
/// tên người đánh giá, số khách hàng trên dashboard. Các bảng khác (đơn, địa chỉ, yêu thích, đánh giá) chỉ lưu UserId,
/// không còn khóa ngoại tới bảng tài khoản.
/// </summary>
public class UserAccount
{
    public string Id { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string Role { get; set; } = "Customer";
    public string Status { get; set; } = "Active";
    public string SecurityStamp { get; set; } = string.Empty;
    public DateTime SecurityStampChangedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Thời điểm (theo Identity) của sự kiện mới nhất đã áp — sự kiện cũ hơn đến trễ thì bỏ qua.</summary>
    public DateTime UpdatedAt { get; set; }
}
