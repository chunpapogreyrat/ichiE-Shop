using IchiEShop.Mail;
using System.Net;
using System.Text.RegularExpressions;

namespace IchiEShop.Identity.Test.TestSupport;

/// <summary>Thay <see cref="IMailSender"/> trong test: giữ thư trong bộ nhớ (không ghi file), có sẵn hàm lấy liên kết đặt lại mật khẩu.</summary>
public class CapturingMailSender : IMailSender
{
    public record Mail(string To, string Subject, string Html);

    private readonly List<Mail> _sent = new();

    /// <summary>Đặt = true để giả lập lỗi gửi thư.</summary>
    public bool Fail { get; set; }

    public IReadOnlyList<Mail> Sent { get { lock (_sent) return _sent.ToList(); } }

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        if (Fail) throw new InvalidOperationException("Giả lập lỗi SMTP");
        lock (_sent) _sent.Add(new Mail(to, subject, htmlBody));
        return Task.CompletedTask;
    }

    public void Clear() { lock (_sent) _sent.Clear(); }

    /// <summary>Liên kết trong thư gần nhất gửi tới <paramref name="to"/> (đã giải mã HTML), hoặc null nếu chưa có thư.</summary>
    public string? LastLinkTo(string to)
    {
        var mail = Sent.LastOrDefault(m => string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase));
        if (mail is null) return null;
        var match = Regex.Match(mail.Html, "href=\"([^\"]+)\"");
        return match.Success ? WebUtility.HtmlDecode(match.Groups[1].Value) : null;
    }

    /// <summary>Mã OTP 6 số trong thư "đặt lại mật khẩu" gần nhất gửi tới <paramref name="to"/>, hoặc null nếu chưa có.</summary>
    public string? LastCodeTo(string to)
    {
        var mail = Sent.LastOrDefault(m => string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase));
        if (mail is null) return null;
        var match = Regex.Match(mail.Html, @">(\d{6})<");
        return match.Success ? match.Groups[1].Value : null;
    }

    /// <summary>Tách email + token từ liên kết (đúng như trình duyệt/MVC sẽ đọc từ query string).</summary>
    public static (string Email, string Token) ParseLink(string link)
    {
        var uri = new Uri(link);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        return (query["email"]!, query["token"]!);
    }
}
