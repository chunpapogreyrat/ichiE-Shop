using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using IchiEShop.Identity.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace IchiEShop.Identity.Infrastructure.Mail;

/// <summary>
/// Giả lập gửi email: ghi mỗi thư thành một file .html trong thư mục <c>Email:OutboxPath</c> (mặc định <c>mail-outbox</c>,
/// tính từ thư mục chạy của Identity service). Mở file bằng trình duyệt để bấm liên kết như khi nhận thư thật.
/// Muốn gửi thật: viết một <see cref="IMailSender"/> dùng SMTP rồi đổi dòng đăng ký trong IdentityInfrastructureExtensions.
/// </summary>
public class FileMailSender : IMailSender
{
    private static readonly Regex UnsafeFileChars = new("[^a-z0-9._-]", RegexOptions.Compiled);
    private readonly string _outbox;

    public FileMailSender(IConfiguration config)
    {
        var path = config["Email:OutboxPath"];
        _outbox = Path.GetFullPath(string.IsNullOrWhiteSpace(path) ? "mail-outbox" : path);
    }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_outbox);

        var safeTo = UnsafeFileChars.Replace(to.ToLowerInvariant().Replace("@", "_at_"), "-");
        var file = Path.Combine(_outbox, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}-{safeTo}.html");

        var html = new StringBuilder()
            .AppendLine("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\"><meta name=\"referrer\" content=\"no-referrer\">")
            .AppendLine($"<title>{WebUtility.HtmlEncode(subject)}</title></head><body>")
            .AppendLine($"<p><strong>Đến:</strong> {WebUtility.HtmlEncode(to)}<br><strong>Tiêu đề:</strong> {WebUtility.HtmlEncode(subject)}<br><em>(Email giả lập — hệ thống đang ghi ra file thay vì gửi thật)</em></p><hr>")
            .AppendLine(htmlBody)
            .AppendLine("</body></html>")
            .ToString();

        await File.WriteAllTextAsync(file, html, new UTF8Encoding(false), cancellationToken);
    }
}
