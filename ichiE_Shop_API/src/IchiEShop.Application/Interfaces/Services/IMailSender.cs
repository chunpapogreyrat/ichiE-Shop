namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Gửi email hệ thống (đặt lại mật khẩu…). Bản hiện tại ghi ra file (mail-outbox/) thay vì gửi thật; đổi bản cài đặt là đủ để gửi SMTP.</summary>
public interface IMailSender
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
