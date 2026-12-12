using System.Security.Cryptography;
using System.Text;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Mail;
using IchiEShop.SharedKernel;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static IchiEShop.Mail.MailLayout;

namespace IchiEShop.Identity.Application.Services;

/// <summary>
/// Xác nhận email khách tự nhập khi Facebook không trả email: gửi mã 6 số, khách nhập lại mã để chứng minh hộp thư là của
/// mình. Mã gắn với <b>cả tài khoản Facebook lẫn email</b> — mã xin cho cặp này không dùng được cho cặp khác. Chỉ giữ bản băm
/// trong bộ nhớ, hết hạn sau <see cref="AccountRecoveryService.OtpLifetime"/>.
/// <para>Giới hạn đếm theo <b>email</b> (chống spam hộp thư người khác và chống đoán mã bằng nhiều tài khoản Facebook) và theo
/// <b>tài khoản Facebook</b> (chống một người rải thư tới nhiều địa chỉ); cùng ngưỡng với quên mật khẩu.</para>
/// <para>Bước gửi mã không cho biết email đã có tài khoản hay chưa: mọi email đều nhận mã như nhau.</para>
/// </summary>
public class ExternalEmailOtpService : IExternalEmailOtpService
{
    public const string InvalidCodeMessage =
        "Mã xác nhận không đúng hoặc đã hết hạn. Nếu nhập sai nhiều lần, hãy bấm \"Gửi lại mã\" để nhận mã mới.";
    public const string TooManyMessage = "Bạn đã yêu cầu hoặc nhập sai mã quá nhiều lần. Vui lòng thử lại sau, hoặc đăng ký bằng email ở ô Đăng ký.";

    private readonly IMemoryCache _cache;
    private readonly IMailSender _mail;
    private readonly MailOptions _mailOptions;
    private readonly ILogger<ExternalEmailOtpService> _logger;
    private readonly TimeProvider _time;
    private readonly RateWindow _rate;

    private sealed class PendingCode
    {
        public required byte[] Hash { get; init; }
        public required DateTimeOffset ExpiresAt { get; init; }
        public int Failed;
    }

    public ExternalEmailOtpService(IMemoryCache cache, IMailSender mail, ILogger<ExternalEmailOtpService> logger,
        TimeProvider? time = null, IOptions<MailOptions>? mailOptions = null)
    {
        _cache = cache;
        _mail = mail;
        _logger = logger;
        _time = time ?? TimeProvider.System;
        _mailOptions = mailOptions?.Value ?? new MailOptions();
        _rate = new RateWindow(cache, _time);
    }

    private static string Norm(string email) => email.Trim().ToUpperInvariant();
    private static string CodeKey(string login, string email) => $"extotp:{login}:{Norm(email)}";
    private static string SentKey(string who) => $"extsent:{who}";
    private static string FailKey(string who) => $"extfail:{who}";
    private static byte[] Hash(string login, string email, string code) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"{login}:{Norm(email)}:{code}"));

    private bool Locked(string login, string email) =>
        _rate.Count(FailKey(Norm(email)), AccountRecoveryService.FailureWindow) >= AccountRecoveryService.MaxFailedPerDay
        || _rate.Count(FailKey(login), AccountRecoveryService.FailureWindow) >= AccountRecoveryService.MaxFailedPerDay;

    public async Task SendAsync(string provider, string subject, string email)
    {
        email = email.Trim();
        var login = $"{provider}/{subject}";
        if (Locked(login, email)
            || _rate.Count(SentKey(Norm(email)), AccountRecoveryService.CodeWindow) >= AccountRecoveryService.MaxCodesPerHour
            || _rate.Count(SentKey(login), AccountRecoveryService.CodeWindow) >= AccountRecoveryService.MaxCodesPerHour)
        {
            _logger.LogWarning("Từ chối gửi mã xác nhận email cho {Provider}: vượt giới hạn.", provider);
            throw new BusinessException(TooManyMessage);
        }

        var cooldownKey = $"extcool:{Norm(email)}";
        if (_cache.TryGetValue(cooldownKey, out DateTimeOffset last) && _time.GetUtcNow() - last < AccountRecoveryService.ResendCooldown)
            throw new BusinessException("ichiE vừa gửi mã tới email này. Bạn kiểm tra hộp thư (cả mục Spam), hoặc đợi 1 phút rồi gửi lại.");

        _cache.Set(cooldownKey, _time.GetUtcNow(), AccountRecoveryService.ResendCooldown);
        _rate.Hit(SentKey(Norm(email)), AccountRecoveryService.CodeWindow);
        _rate.Hit(SentKey(login), AccountRecoveryService.CodeWindow);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _cache.Set(CodeKey(login, email), new PendingCode
        {
            Hash = Hash(login, email, code), ExpiresAt = _time.GetUtcNow().Add(AccountRecoveryService.OtpLifetime)
        }, AccountRecoveryService.OtpLifetime);

        try
        {
            await _mail.SendAsync(new MailContent
            {
                To = email,
                Subject = "ichiE Shop — Mã xác nhận email",   // không đưa mã vào tiêu đề (hiện trên màn hình khóa)
                Html = BuildBody(_mailOptions, provider, email, code),
                Images = [Logo],
            });
        }
        catch (Exception ex)
        {
            // Khách đang chờ thư: báo thật để họ thử lại, không bắt đợi hết 1 phút.
            _cache.Remove(CodeKey(login, email));
            _cache.Remove(cooldownKey);
            _logger.LogError(ex, "Không gửi được mã xác nhận email cho đăng nhập {Provider}.", provider);
            throw new BusinessException("Chưa gửi được mã tới email này. Bạn kiểm tra lại địa chỉ rồi thử lại nhé.");
        }
    }

    public void Verify(string provider, string subject, string email, string code)
    {
        var login = $"{provider}/{subject}";
        if (Locked(login, email)) throw new BusinessException(TooManyMessage);
        var key = CodeKey(login, email);
        if (!_cache.TryGetValue(key, out PendingCode? pending) || pending is null || pending.ExpiresAt <= _time.GetUtcNow())
            throw new BusinessException(InvalidCodeMessage);
        if (CryptographicOperations.FixedTimeEquals(Hash(login, email, code.Trim()), pending.Hash)) return;

        var byEmail = _rate.Hit(FailKey(Norm(email)), AccountRecoveryService.FailureWindow);
        var byLogin = _rate.Hit(FailKey(login), AccountRecoveryService.FailureWindow);
        if (Interlocked.Increment(ref pending.Failed) >= AccountRecoveryService.MaxAttempts
            || Math.Max(byEmail, byLogin) >= AccountRecoveryService.MaxFailedPerDay)
            _cache.Remove(key);
        throw new BusinessException(InvalidCodeMessage);
    }

    public void Consume(string provider, string subject, string email) => _cache.Remove(CodeKey($"{provider}/{subject}", email));

    private static string BuildBody(MailOptions o, string provider, string email, string code)
    {
        var minutes = (int)AccountRecoveryService.OtpLifetime.TotalMinutes;
        // KHÔNG đưa tên Facebook vào thư: người yêu cầu tự đặt tên, có thể mượn thư của shop để gửi lời dụ dỗ cho người khác.
        var rows =
            Hero(Pill("Bảo mật tài khoản"), "Xác nhận email của bạn",
                $"Một tài khoản {E(provider)} vừa dùng địa chỉ email này để đăng nhập ichiE Shop. Nếu đó là bạn, mã xác nhận là:") +
            Section(CodeBox(code), 20) +
            Section($"""<p style="margin:0;font-size:15px;line-height:24px;color:{Muted}">Nhập mã này trên trang đăng nhập để hoàn tất. Mã hết hạn sau <b style="color:{Ink}">{minutes} phút</b> và bị hủy nếu nhập sai {AccountRecoveryService.MaxAttempts} lần.</p>""", 18) +
            Section(Notice($"<b>Không chia sẻ mã này cho bất kỳ ai.</b> Người có mã có thể gắn {E(provider)} của họ vào tài khoản ichiE dùng email này.", Tone.Orange), 18) +
            Section($"""<p style="margin:0;font-size:13px;line-height:20px;color:{Faint}">Nếu không phải bạn, cứ bỏ qua email này — sẽ không có gì thay đổi.</p>""", 16);
        return Page(o, "Mã xác nhận email", $"Mã có hiệu lực {minutes} phút. Không chia sẻ mã cho bất kỳ ai.", rows,
            $"Thư gửi tới {E(email)} vì có người dùng email này để đăng nhập ichiE Shop bằng {E(provider)}.");
    }

    /// <summary>Ô mã lớn, giãn cách để dễ đọc — giống thư quên mật khẩu.</summary>
    internal static string CodeBox(string code) =>
        $"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td align="center" style="background:{SoftBlue};border:1px solid #CFE2F6;border-radius:16px;padding:18px 10px;font-family:Consolas,'Courier New',monospace;font-size:36px;line-height:40px;font-weight:800;letter-spacing:12px;color:{Blue}">{code}</td></tr></table>""";
}
