using IchiEShop.Mail;

namespace IchiEShop.Test.TestSupport;

/// <summary>Ghi lại thư thay vì gửi thật. Đọc ra là bản chụp nên an toàn khi consumer còn đang gửi ở luồng khác.</summary>
public sealed class RecordingMail : IMailSender
{
    private readonly List<MailContent> _sent = new();

    public IReadOnlyList<MailContent> Full { get { lock (_sent) return _sent.ToList(); } }
    public IReadOnlyList<(string To, string Subject, string Body)> Sent => Full.Select(m => (m.To, m.Subject, m.Html)).ToList();

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default) =>
        SendAsync(new MailContent { To = to, Subject = subject, Html = htmlBody }, ct);

    public Task SendAsync(MailContent mail, CancellationToken ct = default)
    {
        lock (_sent) _sent.Add(mail);
        return Task.CompletedTask;
    }
}

/// <summary>Ảnh giả: trả ảnh 3 byte cho mọi URL bắt đầu bằng "assets/", còn lại coi như tải lỗi.</summary>
public sealed class FakeImages : IMailImageSource
{
    public List<string?> Asked { get; } = new();
    public Task<(string? Src, InlineImage? Image)> GetAsync(string? url, string contentId, CancellationToken ct = default)
    {
        lock (Asked) Asked.Add(url);
        return Task.FromResult(url?.StartsWith("assets/") == true
            ? ($"cid:{contentId}", new InlineImage(contentId, [1, 2, 3], "image/jpeg"))
            : ((string?)null, (InlineImage?)null));
    }
}
