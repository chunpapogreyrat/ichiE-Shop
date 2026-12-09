using IchiEShop.Mail;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace IchiEShop.Identity.Application.Services;

/// <summary>
/// Quên mật khẩu bằng <b>mã OTP 6 số gửi qua email</b> (FR-01 đề cương): khách nhập email → nhận mã → nhập mã + mật khẩu
/// mới ngay trên trang đăng nhập. Mã ngẫu nhiên (bộ sinh số mật mã), chỉ lưu bản băm trong bộ nhớ của Identity,
/// hết hạn sau <see cref="OtpLifetime"/>, nhập sai <see cref="MaxAttempts"/> lần là hủy, dùng xong là hủy.
/// </summary>
public class AccountRecoveryService : IAccountRecoveryService
{
    /// <summary>Thời gian mã OTP còn hiệu lực.</summary>
    public static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(10);

    /// <summary>Hạn token đặt lại nội bộ của Identity (<c>DataProtectionTokenProviderOptions.TokenLifespan</c>) — token
    /// chỉ sinh ra và dùng ngay trong <see cref="ResetPasswordAsync"/> sau khi mã OTP đúng, không gửi cho ai.</summary>
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);

    /// <summary>Không gửi lại cho cùng một email trong khoảng này — tránh bị lợi dụng để spam hộp thư người khác.</summary>
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    /// <summary>Số lần nhập sai tối đa cho một mã; quá thì mã bị hủy, phải xin mã mới (chặn đoán 1/1.000.000).</summary>
    public const int MaxAttempts = 5;

    /// <summary>Một thông báo cho mọi trường hợp mã không dùng được (sai, hết hạn, đã dùng, email lạ, tài khoản khóa) —
    /// không để người ngoài phân biệt email nào có tài khoản.</summary>
    public const string InvalidCodeMessage = "Mã xác nhận không đúng hoặc đã hết hạn. Nếu nhập sai nhiều lần, hãy bấm \"Gửi lại mã\" để nhận mã mới.";

    private readonly UserManager<AppUser> _userManager;
    private readonly IAccountTransaction _accounts;
    private readonly IMailSender _mail;
    private readonly IMemoryCache _cache;
    private readonly ILogger<AccountRecoveryService> _logger;
    private readonly TimeProvider _time;

    /// <summary>Mã đang chờ của một tài khoản: chỉ giữ bản băm, không giữ mã gốc.</summary>
    private sealed class PendingCode
    {
        public required byte[] Hash { get; init; }
        public required DateTime ExpiresAt { get; init; }
        public int Failed;
    }

    public AccountRecoveryService(
        UserManager<AppUser> userManager,
        IAccountTransaction accounts,
        IMailSender mail,
        IMemoryCache cache,
        ILogger<AccountRecoveryService> logger,
        TimeProvider? time = null)   // test truyền đồng hồ giả để kiểm mã hết hạn
    {
        _userManager = userManager;
        _accounts = accounts;
        _mail = mail;
        _cache = cache;
        _logger = logger;
        _time = time ?? TimeProvider.System;
    }

    private static string CodeKey(AppUser user) => $"pwotp:{user.Id}";

    /// <summary>Băm kèm Id tài khoản: mã của người này không khớp được với tài khoản khác.</summary>
    private static byte[] HashCode(AppUser user, string code) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"{user.Id}:{code}"));

    public async Task RequestPasswordResetAsync(string email)
    {
        email = email.Trim();
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null || user.Status == AccountStatuses.Locked)
            return;

        var cooldownKey = $"pwreset:{user.Id}";
        if (_cache.TryGetValue(cooldownKey, out _))
            return;
        _cache.Set(cooldownKey, true, ResendCooldown);

        // 000000–999999 từ bộ sinh số ngẫu nhiên mật mã (không dùng Random — đoán được).
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _cache.Set(CodeKey(user), new PendingCode { Hash = HashCode(user, code), ExpiresAt = _time.GetUtcNow().UtcDateTime.Add(OtpLifetime) }, OtpLifetime);

        try
        {
            // Không đưa mã vào tiêu đề: tiêu đề hiện trên màn hình khóa điện thoại.
            await _mail.SendAsync(user.Email!, "ichiE Shop — Mã xác nhận đặt lại mật khẩu", BuildBody(user, code));
        }
        catch (Exception ex)
        {
            // Không để lỗi gửi mail biến thành phản hồi khác biệt (lộ email có tài khoản); chỉ ghi log.
            _logger.LogError(ex, "Không gửi được email mã đặt lại mật khẩu cho tài khoản {UserId}", user.Id);
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email.Trim());
        if (user is null || user.Status == AccountStatuses.Locked)
            throw new BusinessException(InvalidCodeMessage);

        var key = CodeKey(user);
        if (!_cache.TryGetValue(key, out PendingCode? pending) || pending is null || pending.ExpiresAt <= _time.GetUtcNow().UtcDateTime)
            throw new BusinessException(InvalidCodeMessage);

        var given = HashCode(user, (dto.Code ?? string.Empty).Trim());
        if (!CryptographicOperations.FixedTimeEquals(given, pending.Hash))
        {
            // Sai quá số lần cho phép → hủy mã; vẫn trả cùng một thông báo để không lộ tài khoản nào đang có mã.
            if (Interlocked.Increment(ref pending.Failed) >= MaxAttempts)
                _cache.Remove(key);
            throw new BusinessException(InvalidCodeMessage);
        }

        // Mã đúng: dùng token đặt lại nội bộ của Identity — đổi mật khẩu + đổi dấu bảo mật → phát sự kiện để Core từ chối
        // mọi token đăng nhập cũ của tài khoản này.
        await _accounts.RunAsync(async () =>
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);
            if (!result.Succeeded)
                // Mật khẩu không đạt chính sách: giữ nguyên mã để khách nhập lại mật khẩu mạnh hơn.
                throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));

            // Người dùng vừa chứng minh sở hữu email → gỡ khóa "đăng nhập sai nhiều lần" nếu có.
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
            user.UpdatedAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);
            return user;
        });

        _cache.Remove(key);   // mỗi mã chỉ dùng một lần
    }

    private static string BuildBody(AppUser user, string code)
    {
        var name = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(user.FullName) ? user.UserName : user.FullName);
        return $"""
            <div style="font-family:Nunito,Arial,sans-serif;max-width:520px;margin:0 auto;color:#26314a">
              <h2 style="color:#2f6fed">ichiE Shop</h2>
              <p>Chào {name},</p>
              <p>Bạn (hoặc ai đó) vừa yêu cầu đặt lại mật khẩu cho tài khoản ichiE Shop gắn với email này. Mã xác nhận của bạn là:</p>
              <p style="font-size:32px;font-weight:800;letter-spacing:10px;color:#185FA5;background:#E6F1FB;border-radius:12px;padding:14px 0;text-align:center;margin:18px 0">{code}</p>
              <p>Nhập mã này ở mục <strong>Quên mật khẩu</strong> trên trang đăng nhập để đặt mật khẩu mới. Mã hết hạn sau
                 <strong>{(int)OtpLifetime.TotalMinutes} phút</strong>, chỉ dùng được <strong>một lần</strong> và bị hủy nếu nhập sai {MaxAttempts} lần.</p>
              <p><strong>Không chia sẻ mã này cho bất kỳ ai</strong>, kể cả người tự xưng là nhân viên ichiE Shop.</p>
              <p>Nếu bạn không yêu cầu, cứ bỏ qua email này — mật khẩu hiện tại vẫn giữ nguyên.</p>
            </div>
            """;
    }
}
