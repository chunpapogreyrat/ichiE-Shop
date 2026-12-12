namespace IchiEShop.Application.DTOs;

// Cùng hình dạng với DTO của Identity service (IchiEShop.Identity.Application.DTOs) — Web MVC đọc phản hồi bằng các lớp này.

public class AuthResponseDto
{
    public string? Token { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string UserName { get; set; } = null!;
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? Phone { get; set; }
    public string? Avatar { get; set; }
    public bool? Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public DateTime CreatedAt { get; set; }
    public string[] Roles { get; set; } = Array.Empty<string>();

    /// <summary>Tài khoản tạo bằng Google/Facebook chưa có mật khẩu → Hồ sơ hiện "Đặt mật khẩu" thay cho "Đổi mật khẩu".</summary>
    public bool HasPassword { get; set; } = true;

    /// <summary>Dịch vụ đăng nhập đã liên kết, vd. <c>["Google", "Facebook"]</c>.</summary>
    public string[] ExternalLogins { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Kết quả <c>POST api/auth/google</c> và <c>api/auth/facebook</c>. <see cref="Status"/>: SignedIn | Created | Linked |
/// LinkRequired | EmailRequired | CodeSent (hai trạng thái cuối chỉ Facebook: hỏi email, rồi hỏi mã 6 số).
/// </summary>
public class ExternalLoginResultDto
{
    public const string LinkRequired = "LinkRequired";
    public const string EmailRequired = "EmailRequired";
    public const string CodeSent = "CodeSent";
    public const string Created = "Created";

    public string Status { get; set; } = null!;
    public AuthResponseDto? Auth { get; set; }
    public string? Email { get; set; }
}
