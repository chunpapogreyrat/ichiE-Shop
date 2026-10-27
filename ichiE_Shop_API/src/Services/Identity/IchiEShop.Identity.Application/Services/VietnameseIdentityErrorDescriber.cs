using Microsoft.AspNetCore.Identity;

namespace IchiEShop.Identity.Application.Services;

/// <summary>Thông báo lỗi ASP.NET Core Identity bằng tiếng Việt (đăng ký, đổi/đặt lại mật khẩu, tạo người dùng ở admin).</summary>
public class VietnameseIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Make(nameof(DefaultError), "Đã xảy ra lỗi, vui lòng thử lại.");
    public override IdentityError ConcurrencyFailure() => Make(nameof(ConcurrencyFailure), "Dữ liệu vừa được người khác thay đổi, vui lòng tải lại rồi thử lại.");
    public override IdentityError PasswordMismatch() => Make(nameof(PasswordMismatch), "Mật khẩu hiện tại không đúng.");
    public override IdentityError InvalidToken() => Make(nameof(InvalidToken), "Mã xác thực không hợp lệ hoặc đã hết hạn.");
    public override IdentityError RecoveryCodeRedemptionFailed() => Make(nameof(RecoveryCodeRedemptionFailed), "Mã khôi phục không hợp lệ.");
    public override IdentityError LoginAlreadyAssociated() => Make(nameof(LoginAlreadyAssociated), "Tài khoản bên ngoài này đã được liên kết với một người dùng khác.");
    public override IdentityError InvalidUserName(string? userName) => Make(nameof(InvalidUserName), $"Tên đăng nhập '{userName}' không hợp lệ (chỉ gồm chữ, số và các ký tự - . _ @ +).");
    public override IdentityError InvalidEmail(string? email) => Make(nameof(InvalidEmail), $"Email '{email}' không hợp lệ.");
    public override IdentityError DuplicateUserName(string? userName) => Make(nameof(DuplicateUserName), $"Tên đăng nhập '{userName}' đã có người dùng.");
    public override IdentityError DuplicateEmail(string? email) => Make(nameof(DuplicateEmail), $"Email '{email}' đã được đăng ký.");
    public override IdentityError InvalidRoleName(string? role) => Make(nameof(InvalidRoleName), $"Tên vai trò '{role}' không hợp lệ.");
    public override IdentityError DuplicateRoleName(string? role) => Make(nameof(DuplicateRoleName), $"Vai trò '{role}' đã tồn tại.");
    public override IdentityError UserAlreadyHasPassword() => Make(nameof(UserAlreadyHasPassword), "Tài khoản này đã có mật khẩu.");
    public override IdentityError UserLockoutNotEnabled() => Make(nameof(UserLockoutNotEnabled), "Tài khoản này chưa bật tính năng khóa tạm thời.");
    public override IdentityError UserAlreadyInRole(string? role) => Make(nameof(UserAlreadyInRole), $"Người dùng đã thuộc vai trò '{role}'.");
    public override IdentityError UserNotInRole(string? role) => Make(nameof(UserNotInRole), $"Người dùng không thuộc vai trò '{role}'.");
    public override IdentityError PasswordTooShort(int length) => Make(nameof(PasswordTooShort), $"Mật khẩu phải có ít nhất {length} ký tự.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Make(nameof(PasswordRequiresUniqueChars), $"Mật khẩu phải có ít nhất {uniqueChars} ký tự khác nhau.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Make(nameof(PasswordRequiresNonAlphanumeric), "Mật khẩu phải có ít nhất một ký tự đặc biệt (ví dụ @ # $ !).");
    public override IdentityError PasswordRequiresDigit() => Make(nameof(PasswordRequiresDigit), "Mật khẩu phải có ít nhất một chữ số (0-9).");
    public override IdentityError PasswordRequiresLower() => Make(nameof(PasswordRequiresLower), "Mật khẩu phải có ít nhất một chữ thường (a-z).");
    public override IdentityError PasswordRequiresUpper() => Make(nameof(PasswordRequiresUpper), "Mật khẩu phải có ít nhất một chữ hoa (A-Z).");

    // Giữ nguyên Code của Identity (một số nơi so khớp theo Code, ví dụ AccountRecoveryService kiểm tra "InvalidToken").
    private static IdentityError Make(string code, string description) => new() { Code = code, Description = description };
}
