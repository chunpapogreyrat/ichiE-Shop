using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IAccountRecoveryService
{
    /// <summary>
    /// Gửi email chứa liên kết đặt lại mật khẩu. KHÔNG bao giờ báo email có tồn tại hay không (chống dò tài khoản):
    /// email lạ, tài khoản bị khóa, hoặc vừa gửi cách đây chưa lâu đều im lặng trả về bình thường.
    /// </summary>
    Task RequestPasswordResetAsync(string email);

    /// <summary>Đặt mật khẩu mới bằng mã trong email. Sai/hết hạn/đã dùng → <see cref="Common.BusinessException"/>.</summary>
    Task ResetPasswordAsync(ResetPasswordDto dto);
}
