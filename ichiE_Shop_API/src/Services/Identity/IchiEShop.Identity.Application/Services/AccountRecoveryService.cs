using IchiEShop.Mail;
using System.Security.Cryptography;
using System.Text;
using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static IchiEShop.Mail.MailLayout;

namespace IchiEShop.Identity.Application.Services;

/// <summary>
/// Quên mật khẩu bằng <b>mã OTP 6 số gửi qua email</b> (FR-01 đề cương): khách nhập email → nhận mã → nhập mã + mật khẩu
/// mới ngay trên trang đăng nhập. Mã ngẫu nhiên (bộ sinh số mật mã), chỉ lưu bản băm trong bộ nhớ của Identity,
/// hết hạn sau <see cref="OtpLifetime"/>, nhập sai <see cref="MaxAttempts"/> lần là hủy, dùng xong là hủy.
/// <para>Chống đoán mã theo <b>từng tài khoản</b> (không theo IP — mọi yêu cầu từ web đều đi qua MVC chung một IP):
/// tối đa <see cref="MaxCodesPerHour"/> mã mỗi giờ, và nhập sai tổng cộng <see cref="MaxFailedPerDay"/> lần trong
/// <see cref="FailureWindow"/> (dồn qua mọi mã) thì khóa chức năng quên mật khẩu của tài khoản đó trong khoảng ấy.
/// Kẻ đoán chỉ còn ~10 lần thử/ngày trên 1.000.000 khả năng. Đăng nhập bằng mật khẩu cũ không bị ảnh hưởng.</para>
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

    /// <summary>Số mã tối đa gửi cho một tài khoản trong một giờ — chặn spam hộp thư và việc xin mã liên tục để đoán.</summary>
    public const int MaxCodesPerHour = 5;
    public static readonly TimeSpan CodeWindow = TimeSpan.FromHours(1);

    /// <summary>Tổng số lần nhập sai (mọi mã) cho phép trong <see cref="FailureWindow"/>; chạm ngưỡng thì khóa quên mật khẩu.</summary>
    public const int MaxFailedPerDay = 10;
    public static readonly TimeSpan FailureWindow = TimeSpan.FromHours(24);

    /// <summary>Một thông báo cho mọi trường hợp mã không dùng được (sai, hết hạn, đã dùng, email lạ, tài khoản khóa) —
    /// không để người ngoài phân biệt email nào có tài khoản.</summary>
    public const string InvalidCodeMessage = "Mã xác nhận không đúng hoặc đã hết hạn. Nếu nhập sai nhiều lần, hãy bấm \"Gửi lại mã\" để nhận mã mới.";

    private readonly UserManager<AppUser> _userManager;
    private readonly IAccountTransaction _accounts;
    private readonly IMailSender _mail;
    private readonly MailOptions _mailOptions;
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

    /// <summary>Bộ đếm trong một khung thời gian (bắt đầu từ lần đầu được đếm). So thời gian bằng <see cref="_time"/>;
    /// hạn của mục trong bộ nhớ chỉ để dọn rác.</summary>
    private sealed class Window
    {
        public DateTimeOffset Start;
        public int Count;
    }

    public AccountRecoveryService(
        UserManager<AppUser> userManager,
        IAccountTransaction accounts,
        IMailSender mail,
        IMemoryCache cache,
        ILogger<AccountRecoveryService> logger,
        TimeProvider? time = null,   // test truyền đồng hồ giả để kiểm mã hết hạn
        IOptions<MailOptions>? mailOptions = null)
    {
        _mailOptions = mailOptions?.Value ?? new MailOptions();
        _userManager = userManager;
        _accounts = accounts;
        _mail = mail;
        _cache = cache;
        _logger = logger;
        _time = time ?? TimeProvider.System;
    }

    private static string CodeKey(AppUser user) => $"pwotp:{user.Id}";
    private static string SentKey(AppUser user) => $"pwsent:{user.Id}";
    private static string FailKey(AppUser user) => $"pwfail:{user.Id}";

    /// <summary>Băm kèm Id tài khoản: mã của người này không khớp được với tài khoản khác.</summary>
    private static byte[] HashCode(AppUser user, string code) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"{user.Id}:{code}"));

    private DateTimeOffset Now => _time.GetUtcNow();

    /// <summary>Số đếm hiện tại của khung (0 nếu chưa có hoặc khung đã hết).</summary>
    private int CountIn(string key, TimeSpan length)
    {
        if (!_cache.TryGetValue(key, out Window? w) || w is null) return 0;
        lock (w) return Now - w.Start >= length ? 0 : w.Count;
    }

    /// <summary>Cộng 1 vào khung (mở khung mới nếu khung cũ đã hết) và trả số đếm sau khi cộng.</summary>
    private int Hit(string key, TimeSpan length)
    {
        var w = _cache.GetOrCreate(key, e => { e.AbsoluteExpirationRelativeToNow = length; return new Window { Start = Now }; })!;
        lock (w)
        {
            if (Now - w.Start >= length) { w.Start = Now; w.Count = 0; }
            return ++w.Count;
        }
    }

    /// <summary>Tài khoản đang bị khóa quên mật khẩu vì nhập sai quá nhiều lần.</summary>
    private bool RecoveryLocked(AppUser user) => CountIn(FailKey(user), FailureWindow) >= MaxFailedPerDay;

    public async Task RequestPasswordResetAsync(string email)
    {
        email = email.Trim();
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null || user.Status == AccountStatuses.Locked)
            return;

        // Mọi lần từ chối dưới đây đều im lặng (API vẫn trả 200 như thường) — không lộ email nào có tài khoản.
        if (RecoveryLocked(user))
        {
            _logger.LogWarning("Bỏ qua yêu cầu mã đặt lại mật khẩu cho tài khoản {UserId}: đang khóa vì nhập sai quá nhiều lần.", user.Id);
            return;
        }

        var cooldownKey = $"pwreset:{user.Id}";
        if (_cache.TryGetValue(cooldownKey, out DateTimeOffset lastSent) && Now - lastSent < ResendCooldown)
            return;
        if (CountIn(SentKey(user), CodeWindow) >= MaxCodesPerHour)
        {
            _logger.LogWarning("Bỏ qua yêu cầu mã đặt lại mật khẩu cho tài khoản {UserId}: đã gửi {Max} mã trong một giờ.", user.Id, MaxCodesPerHour);
            return;
        }
        _cache.Set(cooldownKey, Now, ResendCooldown);
        Hit(SentKey(user), CodeWindow);

        // 000000–999999 từ bộ sinh số ngẫu nhiên mật mã (không dùng Random — đoán được).
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _cache.Set(CodeKey(user), new PendingCode { Hash = HashCode(user, code), ExpiresAt = _time.GetUtcNow().UtcDateTime.Add(OtpLifetime) }, OtpLifetime);

        try
        {
            // Không đưa mã vào tiêu đề: tiêu đề hiện trên màn hình khóa điện thoại.
            await _mail.SendAsync(new MailContent
            {
                To = user.Email!,
                Subject = "ichiE Shop — Mã xác nhận đặt lại mật khẩu",
                Html = BuildBody(_mailOptions, user, code),
                Images = [Logo],
            });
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
        // Đang khóa vì sai quá nhiều: từ chối luôn, kể cả mã đúng (không cho đoán tiếp).
        if (RecoveryLocked(user))
            throw new BusinessException(InvalidCodeMessage);
        if (!_cache.TryGetValue(key, out PendingCode? pending) || pending is null || pending.ExpiresAt <= Now.UtcDateTime)
            throw new BusinessException(InvalidCodeMessage);

        var given = HashCode(user, (dto.Code ?? string.Empty).Trim());
        if (!CryptographicOperations.FixedTimeEquals(given, pending.Hash))
        {
            // Sai quá số lần cho một mã → hủy mã; sai dồn quá ngưỡng trong ngày → khóa quên mật khẩu của tài khoản.
            // Vẫn trả cùng một thông báo để không lộ tài khoản nào đang có mã hay đang bị khóa.
            var failedToday = Hit(FailKey(user), FailureWindow);
            if (Interlocked.Increment(ref pending.Failed) >= MaxAttempts || failedToday >= MaxFailedPerDay)
                _cache.Remove(key);
            if (failedToday == MaxFailedPerDay)
                _logger.LogWarning("Khóa quên mật khẩu tài khoản {UserId} trong {Hours} giờ: nhập sai mã {Max} lần.",
                    user.Id, (int)FailureWindow.TotalHours, MaxFailedPerDay);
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

    private static string BuildBody(MailOptions o, AppUser user, string code)
    {
        var name = string.IsNullOrWhiteSpace(user.FullName) ? user.UserName : user.FullName;
        var minutes = (int)OtpLifetime.TotalMinutes;
        var rows =
            Hero(Pill("Bảo mật tài khoản"), "Mã đặt lại mật khẩu",
                $"Chào <b style=\"color:{Ink}\">{E(name)}</b>, bạn (hoặc ai đó) vừa yêu cầu đặt lại mật khẩu cho tài khoản ichiE Shop gắn với email này. Mã xác nhận của bạn là:") +
            // Mã nằm riêng trong một ô (>123456<) — chữ to, giãn cách để dễ đọc và chép.
            Section($"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td align="center" style="background:{SoftBlue};border:1px solid #CFE2F6;border-radius:16px;padding:18px 10px;font-family:Consolas,'Courier New',monospace;font-size:36px;line-height:40px;font-weight:800;letter-spacing:12px;color:{Blue}">{code}</td></tr></table>""", 20) +
            Section($"""<p style="margin:0;font-size:15px;line-height:24px;color:{Muted}">Nhập mã này ở mục <b style="color:{Ink}">Quên mật khẩu</b> trên trang đăng nhập để đặt mật khẩu mới. Mã hết hạn sau <b style="color:{Ink}">{minutes} phút</b>, chỉ dùng được <b style="color:{Ink}">một lần</b> và bị hủy nếu nhập sai {MaxAttempts} lần.</p>""", 18) +
            Section(Notice("<b>Không chia sẻ mã này cho bất kỳ ai</b>, kể cả người tự xưng là nhân viên ichiE Shop. Shop không bao giờ hỏi mã qua điện thoại hay tin nhắn.", Tone.Orange), 18) +
            Section($"""<p style="margin:0;font-size:13px;line-height:20px;color:{Faint}">Nếu bạn không yêu cầu, cứ bỏ qua email này — mật khẩu hiện tại vẫn giữ nguyên.</p>""", 16);

        // Dòng xem trước KHÔNG chứa mã (hiện trên màn hình khóa điện thoại như tiêu đề).
        return Page(o, "Mã đặt lại mật khẩu", $"Mã có hiệu lực {minutes} phút. Không chia sẻ mã cho bất kỳ ai.", rows,
            $"Thư gửi tới {E(user.Email)} vì có yêu cầu đặt lại mật khẩu tài khoản ichiE Shop.");
    }
}
