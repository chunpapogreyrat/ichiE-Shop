using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace IchiEShop.Mail;

/// <summary>
/// Gửi thư THẬT qua máy chủ SMTP (MailKit). Dùng khi <c>Email:Smtp:Host</c> có giá trị; không khai báo thì hệ thống
/// dùng <see cref="FileMailSender"/> ghi thư ra file — xem <c>IdentityInfrastructureExtensions</c>.
/// </summary>
/// <remarks>
/// Mỗi lần gửi mở một kết nối riêng rồi đóng: thư của hệ thống này thưa (quên mật khẩu, xác nhận đơn) nên giữ kết nối
/// lâu không đáng, mà còn dễ bị máy chủ thư ngắt giữa chừng.
/// Lỗi gửi được NÉM RA cho nơi gọi quyết định — chỗ quên mật khẩu đã bắt và chỉ ghi log, để không lộ email nào có tài khoản.
/// </remarks>
public class SmtpMailSender : IMailSender
{
    private readonly MailOptions _options;
    private readonly ILogger<SmtpMailSender> _logger;

    public SmtpMailSender(IOptions<MailOptions> options, ILogger<SmtpMailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var smtp = _options.Smtp;
        if (!smtp.IsConfigured)
            throw new InvalidOperationException("Chưa khai báo Email:Smtp:Host — không gửi thư thật được.");
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(_options.From));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        using var client = new SmtpClient { Timeout = smtp.TimeoutSeconds * 1000 };
        await client.ConnectAsync(smtp.Host!, smtp.Port, SecurityFor(smtp), cancellationToken);
        if (!string.IsNullOrWhiteSpace(smtp.User))
            await client.AuthenticateAsync(smtp.User, smtp.Password ?? string.Empty, cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);

        _logger.LogInformation("Đã gửi thư tới {To} qua {Host}:{Port} — {Subject}", to, smtp.Host, smtp.Port, subject);
    }

    /// <summary>Cách mã hóa kết nối. Xem <see cref="SmtpOptions.Security"/>.</summary>
    public static SecureSocketOptions SecurityFor(SmtpOptions smtp) => smtp.Security?.Trim().ToLowerInvariant() switch
    {
        "none" => SecureSocketOptions.None,
        "starttls" => SecureSocketOptions.StartTls,
        "sslonconnect" or "ssl" => SecureSocketOptions.SslOnConnect,
        // Auto: cổng 465 là SSL ngay từ đầu; cổng khác thì dùng STARTTLS nếu máy chủ hỗ trợ, không thì gửi thường
        // (máy chủ thư thử trong Docker không có TLS vẫn chạy).
        _ => smtp.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable,
    };
}
