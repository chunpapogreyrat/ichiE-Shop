using IchiEShop.Mail;
using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Domain;

namespace IchiEShop.Identity.Application.Interfaces;

public interface ITokenService
{
    /// <summary>JWT ký RS256 bằng khóa riêng của Identity; service khác kiểm bằng khóa công khai (JWKS).</summary>
    (string token, DateTime expiresAt) CreateToken(AppUser user, IEnumerable<string> roles);
}

public interface IAccountRecoveryService
{
    /// <summary>
    /// Gửi email chứa mã OTP 6 số để đặt lại mật khẩu. KHÔNG bao giờ báo email có tồn tại hay không (chống dò tài khoản):
    /// email lạ, tài khoản bị khóa, hoặc vừa gửi cách đây chưa lâu đều im lặng trả về bình thường.
    /// </summary>
    Task RequestPasswordResetAsync(string email);

    /// <summary>Đặt mật khẩu mới bằng mã OTP trong email. Sai/hết hạn/đã dùng → <see cref="BusinessException"/>.</summary>
    Task ResetPasswordAsync(ResetPasswordDto dto);
}

/// <summary>Thông tin lấy từ ID token Google (đã kiểm chữ ký, người phát, hạn và client ID).</summary>
/// <param name="Subject">Mã tài khoản Google (<c>sub</c>) — cố định suốt đời tài khoản, dùng làm khóa liên kết.</param>
public sealed record GoogleIdentity(string Subject, string Email, bool EmailVerified, string? Name);

public interface IGoogleTokenValidator
{
    /// <summary>Đã cấu hình Client ID (<c>Google:ClientId</c>) chưa — chưa thì tắt đăng nhập Google.</summary>
    bool Enabled { get; }

    /// <summary>Kiểm ID token Google gửi cho trình duyệt. Không hợp lệ / hết hạn / sai client → <c>null</c>.</summary>
    Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken ct = default);
}

/// <summary>Đăng nhập / đăng ký bằng Google: tìm tài khoản đã liên kết, tạo tài khoản mới, hoặc liên kết với tài khoản cũ.</summary>
public interface IGoogleSignInService
{
    Task<GoogleSignInResult> SignInAsync(GoogleLoginDto dto);
}

/// <param name="Status">Một trong <see cref="GoogleLoginStatuses"/>.</param>
/// <param name="User">Tài khoản đăng nhập vào; <c>null</c> khi còn chờ nhập mật khẩu để liên kết.</param>
public sealed record GoogleSignInResult(string Status, AppUser? User, string Email);

/// <summary>
/// Mọi thay đổi tài khoản đi qua đây: thay đổi (qua UserManager) và sự kiện <c>UserAccountChanged</c> được ghi trong
/// <b>cùng một giao dịch CSDL</b> (Transactional Outbox) — lưu được tài khoản thì chắc chắn có sự kiện cho service khác,
/// lỗi giữa chừng thì không có gì được lưu.
/// </summary>
public interface IAccountTransaction
{
    /// <param name="change">Thực hiện thay đổi, trả về tài khoản sau khi đổi (để dựng sự kiện).</param>
    Task RunAsync(Func<Task<AppUser>> change);
}
