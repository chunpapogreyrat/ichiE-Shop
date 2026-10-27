namespace IchiEShop.UserDirectory;

/// <summary>
/// Bản sao CHỈ-ĐỌC của tài khoản (bảng <c>UserDirectory</c>) — dữ liệu gốc nằm ở Identity service (microservice G2).
/// Service giữ bản sao không sửa tài khoản; bản sao được cập nhật bằng sự kiện <c>UserAccountChanged</c> qua RabbitMQ, và
/// tự thêm khi service gặp token hợp lệ của một tài khoản chưa có (sự kiện chưa kịp tới). Dùng để kiểm phiên (khóa / dấu
/// bảo mật); Core còn dùng để lấy tên người đánh giá, đếm khách trên dashboard.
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
