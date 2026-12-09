namespace IchiEShop.Mail;

/// <summary>
/// Gửi một thư. Hai bản cài đặt: <see cref="SmtpMailSender"/> (gửi thật) và <see cref="FileMailSender"/> (ghi ra file
/// để xem bằng trình duyệt). Hệ thống tự chọn theo cấu hình — xem <c>MailServiceCollectionExtensions.AddIchiEMail</c>.
/// </summary>
public interface IMailSender
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);

    /// <summary>Gửi thư đủ phần: HTML + chữ thường + ảnh gắn trong thư. Mặc định (bản giả trong test) chỉ chuyển HTML.</summary>
    Task SendAsync(MailContent mail, CancellationToken cancellationToken = default) =>
        SendAsync(mail.To, mail.Subject, mail.Html, cancellationToken);
}
