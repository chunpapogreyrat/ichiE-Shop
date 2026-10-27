using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Domain;

namespace IchiEShop.Identity.Application.Interfaces;

public interface ITokenService
{
    /// <summary>JWT ký RS256 bằng khóa riêng của Identity; service khác kiểm bằng khóa công khai (JWKS).</summary>
    (string token, DateTime expiresAt) CreateToken(AppUser user, IEnumerable<string> roles);
}

/// <summary>Gửi email hệ thống (đặt lại mật khẩu…). Bản hiện tại ghi ra file (mail-outbox/) thay vì gửi thật; đổi bản cài đặt là đủ để gửi SMTP.</summary>
public interface IMailSender
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
}

public interface IAccountRecoveryService
{
    /// <summary>
    /// Gửi email chứa liên kết đặt lại mật khẩu. KHÔNG bao giờ báo email có tồn tại hay không (chống dò tài khoản):
    /// email lạ, tài khoản bị khóa, hoặc vừa gửi cách đây chưa lâu đều im lặng trả về bình thường.
    /// </summary>
    Task RequestPasswordResetAsync(string email);

    /// <summary>Đặt mật khẩu mới bằng mã trong email. Sai/hết hạn/đã dùng → <see cref="BusinessException"/>.</summary>
    Task ResetPasswordAsync(ResetPasswordDto dto);
}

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
