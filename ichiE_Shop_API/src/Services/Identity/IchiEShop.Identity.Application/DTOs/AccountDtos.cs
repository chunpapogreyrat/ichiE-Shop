using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Identity.Application.DTOs;

// Hợp đồng HTTP của Identity service. Tên trường JSON giữ đúng như khi các API này còn nằm trong Web API cũ —
// Web MVC đọc bằng các lớp cùng hình dạng trong IchiEShop.Application.DTOs nên không phải sửa.

public static class AccountRules
{
    public const string PhonePattern = @"^[0-9+\s().-]{8,20}$";
    public const string PhoneMessage = "Số điện thoại không hợp lệ.";   // giống InputRules của Core
}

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

    /// <summary>Tài khoản đã có mật khẩu chưa — tài khoản tạo bằng Google/Facebook thì chưa (Hồ sơ hiện "Đặt mật khẩu").</summary>
    public bool HasPassword { get; set; }

    /// <summary>Các dịch vụ đăng nhập đã liên kết, vd. <c>["Google", "Facebook"]</c>.</summary>
    public string[] ExternalLogins { get; set; } = Array.Empty<string>();
}

/// <summary>Kết quả đăng nhập bằng Google / Facebook.</summary>
public static class ExternalLoginStatuses
{
    /// <summary>Tài khoản đã liên kết từ trước — đăng nhập luôn.</summary>
    public const string SignedIn = "SignedIn";
    /// <summary>Email chưa có tài khoản — vừa tạo tài khoản khách hàng mới.</summary>
    public const string Created = "Created";
    /// <summary>Email đã có tài khoản, khách vừa nhập đúng mật khẩu → đã liên kết vào tài khoản đó.</summary>
    public const string Linked = "Linked";
    /// <summary>Email đã có tài khoản (đăng ký bằng mật khẩu) — cần nhập mật khẩu một lần để liên kết.</summary>
    public const string LinkRequired = "LinkRequired";
    /// <summary>Facebook không trả email — trang hỏi khách nhập email, gọi lại kèm <see cref="FacebookLoginDto.Email"/>.</summary>
    public const string EmailRequired = "EmailRequired";
    /// <summary>Đã gửi mã 6 số tới email khách nhập — gọi lại kèm cả <see cref="FacebookLoginDto.Code"/>.</summary>
    public const string CodeSent = "CodeSent";
}

public class GoogleLoginDto
{
    /// <summary>ID token (JWT) Google trả cho trình duyệt qua nút "Đăng nhập bằng Google".</summary>
    [Required(ErrorMessage = "Thiếu thông tin đăng nhập Google.")]
    [StringLength(4096, ErrorMessage = "Thông tin đăng nhập Google không hợp lệ.")]
    public string IdToken { get; set; } = null!;

    /// <summary>Mật khẩu tài khoản ichiE cũ — chỉ gửi ở bước liên kết (khi lần trước trả <see cref="ExternalLoginStatuses.LinkRequired"/>).</summary>
    [StringLength(100)]
    public string? Password { get; set; }
}

public class FacebookLoginDto
{
    /// <summary>Access token Facebook trả cho trình duyệt qua nút "Tiếp tục với Facebook" (Facebook JavaScript SDK).</summary>
    [Required(ErrorMessage = "Thiếu thông tin đăng nhập Facebook.")]
    [StringLength(4096, ErrorMessage = "Thông tin đăng nhập Facebook không hợp lệ.")]
    public string AccessToken { get; set; } = null!;

    /// <summary>Mật khẩu tài khoản ichiE cũ — chỉ gửi ở bước liên kết (khi lần trước trả <see cref="ExternalLoginStatuses.LinkRequired"/>).</summary>
    [StringLength(100)]
    public string? Password { get; set; }

    /// <summary>Email khách tự nhập khi Facebook không trả email. Facebook có trả email thì bỏ qua trường này.</summary>
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string? Email { get; set; }

    /// <summary>Mã 6 số đã gửi tới <see cref="Email"/>. Trống = yêu cầu gửi mã.</summary>
    [StringLength(10, ErrorMessage = "Mã xác nhận gồm 6 chữ số.")]
    public string? Code { get; set; }
}

public class ExternalLoginResultDto
{
    public string Status { get; set; } = null!;
    /// <summary>Có khi đã đăng nhập (<c>SignedIn</c>, <c>Created</c>, <c>Linked</c>).</summary>
    public AuthResponseDto? Auth { get; set; }
    /// <summary>Email từ Google/Facebook — của chính người vừa đăng nhập nên trả nguyên để hiện ở bước liên kết.</summary>
    public string? Email { get; set; }
}

// 256 = độ dài cột UserName / Email. Phải chặn ở DTO: từ bản vá GHSA-fq9x-gv3c-8fxr, ASP.NET Identity ném lỗi (→ 500) khi
// chuẩn hóa chuỗi có dấu dài hơn 256 ký tự; trước bản vá thì chuỗi dài làm tốn CPU ngay ở bước chưa đăng nhập.
public class LoginDto
{
    [Required]
    [StringLength(256, ErrorMessage = "Tên đăng nhập không quá 256 ký tự.")]
    public string UserName { get; set; } = null!;
    [Required] public string Password { get; set; } = null!;
}

public class RegisterDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = null!;
    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Tên đăng nhập không quá 100 ký tự.")]
    public string UserName { get; set; } = null!;
    [Required(ErrorMessage = "Email là bắt buộc."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string Email { get; set; } = null!;
    [Required(ErrorMessage = "Mật khẩu là bắt buộc."), MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    [StringLength(100, ErrorMessage = "Mật khẩu không quá 100 ký tự.")]
    public string Password { get; set; } = null!;
    [RegularExpression(AccountRules.PhonePattern, ErrorMessage = AccountRules.PhoneMessage)]
    public string? Phone { get; set; }
}

public class UpdateProfileDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = null!;
    [RegularExpression(AccountRules.PhonePattern, ErrorMessage = AccountRules.PhoneMessage)]
    public string? Phone { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public bool? Gender { get; set; }
}

public class ChangePasswordDto
{
    /// <summary>Bắt buộc với tài khoản đã có mật khẩu; tài khoản tạo bằng Google/Facebook (chưa có mật khẩu) để trống = đặt mật khẩu lần đầu.</summary>
    public string? CurrentPassword { get; set; }

    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = null!;
}

public class ForgotPasswordDto
{
    [Required(ErrorMessage = "Nhập email đã đăng ký."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(256, ErrorMessage = "Email không quá 256 ký tự.")]
    public string Email { get; set; } = null!;
}

public class ResetPasswordDto
{
    [Required(ErrorMessage = "Thiếu email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(256, ErrorMessage = "Email không quá 256 ký tự.")]
    public string Email { get; set; } = null!;

    /// <summary>Mã OTP 6 số gửi qua email.</summary>
    [Required(ErrorMessage = "Nhập mã xác nhận trong email.")]
    [RegularExpression(@"^\s*\d{6}\s*$", ErrorMessage = "Mã xác nhận gồm 6 chữ số.")]
    public string Code { get; set; } = null!;

    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = null!;
}

public class UserAdminDto
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>Tạo tài khoản mới (Admin). Email dùng làm tên đăng nhập.</summary>
public class CreateUserDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email là bắt buộc.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Số điện thoại không quá 30 ký tự.")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vai trò là bắt buộc.")]
    public string Role { get; set; } = "Customer";

    public string? Status { get; set; }
}

/// <summary>Sửa tài khoản: không đổi email/mật khẩu (mật khẩu do người dùng tự đổi).</summary>
public class UpdateUserDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Họ tên không quá 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Số điện thoại không quá 30 ký tự.")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Vai trò là bắt buộc.")]
    public string Role { get; set; } = "Customer";

    public string? Status { get; set; }
}
