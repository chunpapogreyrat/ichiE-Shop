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
}

public class LoginDto
{
    [Required] public string UserName { get; set; } = null!;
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
    [Required(ErrorMessage = "Nhập mật khẩu hiện tại.")]
    public string CurrentPassword { get; set; } = null!;

    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = null!;
}

public class ForgotPasswordDto
{
    [Required(ErrorMessage = "Nhập email đã đăng ký."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = null!;
}

public class ResetPasswordDto
{
    [Required(ErrorMessage = "Thiếu email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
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
