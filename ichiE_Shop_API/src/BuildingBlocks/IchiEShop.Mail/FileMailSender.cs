using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace IchiEShop.Mail;

/// <summary>
/// Giả lập gửi email: ghi mỗi thư thành một file .html trong thư mục <c>Email:OutboxPath</c> (mặc định <c>mail-outbox</c>,
/// tính từ thư mục chạy của Identity service). Mở file bằng trình duyệt để bấm liên kết như khi nhận thư thật.
/// Dùng khi KHÔNG khai báo <c>Email:Smtp:Host</c>; khai báo rồi thì hệ thống chuyển sang <see cref="SmtpMailSender"/>.
/// </summary>
public class FileMailSender : IMailSender
{
    private static readonly Regex UnsafeFileChars = new("[^a-z0-9._-]", RegexOptions.Compiled);
    private readonly string _outbox;

    public FileMailSender(IOptions<MailOptions> options)
    {
        var path = options.Value.OutboxPath;
        _outbox = Path.GetFullPath(string.IsNullOrWhiteSpace(path) ? "mail-outbox" : path);
    }

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default) =>
        SendAsync(new MailContent { To = to, Subject = subject, Html = htmlBody }, cancellationToken);

    /// <summary>Ảnh gắn trong thư (<c>cid:</c>) được thay bằng data URI để file .html tự mở được trong trình duyệt.</summary>
    public async Task SendAsync(MailContent mail, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_outbox);

        var safeTo = UnsafeFileChars.Replace(mail.To.ToLowerInvariant().Replace("@", "_at_"), "-");
        var file = Path.Combine(_outbox, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}-{safeTo}.html");

        await File.WriteAllTextAsync(file, ToPreviewHtml(mail), new UTF8Encoding(false), cancellationToken);
    }

    /// <summary>Thư thành một trang HTML xem được bằng trình duyệt: ảnh cid → data URI, thêm dòng "Đến / Tiêu đề" ở đầu.</summary>
    public static string ToPreviewHtml(MailContent mail)
    {
        var body = mail.Html;
        foreach (var image in mail.Images)
            body = body.Replace($"cid:{image.ContentId}\"", $"data:{image.MediaType};base64,{Convert.ToBase64String(image.Data)}\"");

        var banner = $"<p style=\"font:13px Arial,sans-serif;margin:0;padding:10px 14px;background:#fff8e1;border-bottom:1px solid #f0e0b0\"><strong>Đến:</strong> {WebUtility.HtmlEncode(mail.To)} · <strong>Tiêu đề:</strong> {WebUtility.HtmlEncode(mail.Subject)} · <em>(Email giả lập — hệ thống đang ghi ra file thay vì gửi thật)</em></p>";

        // Thư dựng bằng MailLayout đã là trang hoàn chỉnh → chèn dòng thông tin ngay sau thẻ <body>.
        var bodyTag = BodyTag.Match(body);
        if (bodyTag.Success)
            return body.Insert(bodyTag.Index + bodyTag.Length, banner);

        return new StringBuilder()
            .AppendLine("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\"><meta name=\"referrer\" content=\"no-referrer\">")
            .AppendLine($"<title>{WebUtility.HtmlEncode(mail.Subject)}</title></head><body>")
            .AppendLine(banner)
            .AppendLine(body)
            .AppendLine("</body></html>")
            .ToString();
    }

    private static readonly Regex BodyTag = new("<body[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}
