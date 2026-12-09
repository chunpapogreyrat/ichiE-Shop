using System.Security.Cryptography;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static IchiEShop.Mail.MailLayout;

namespace IchiEShop.Services.Services;

/// <summary>
/// Đăng ký nhận tin theo kiểu <b>xác nhận hai bước</b> (double opt-in): form chỉ tạo bản ghi "chờ xác nhận" và gửi thư có
/// nút xác nhận; chủ hộp thư bấm thì mới nhận thư quảng cáo — đúng yêu cầu "đồng ý trước" của Nghị định 91/2020 và
/// chặn việc nhập email người khác. Kết quả trả về luôn như nhau để không dò được email nào đã đăng ký.
/// </summary>
public class NewsletterService : INewsletterService
{
    private readonly IchiEShopDbContext _db;
    private readonly IMailSender _mail;
    private readonly MailOptions _mailOptions;
    private readonly NewsletterOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<NewsletterService> _logger;

    public NewsletterService(IchiEShopDbContext db, IMailSender mail, ILogger<NewsletterService> logger,
        IOptions<MailOptions>? mailOptions = null, IOptions<NewsletterOptions>? options = null, TimeProvider? time = null)
    {
        _db = db;
        _mail = mail;
        _logger = logger;
        _mailOptions = mailOptions?.Value ?? new MailOptions();
        _options = options?.Value ?? new NewsletterOptions();
        _time = time ?? TimeProvider.System;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public static string Normalize(string email) => email.Trim().ToLowerInvariant();

    public static string NewToken() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));

    public async Task SubscribeAsync(string email, string source = "Footer")
    {
        var address = Normalize(email);
        if (address.Length is 0 or > 150 || !address.Contains('@'))
            throw new BusinessException("Email không hợp lệ.");

        var now = Now;
        var sub = await _db.NewsletterSubscribers.FirstOrDefaultAsync(x => x.Email == address);
        if (sub is null)
        {
            sub = new NewsletterSubscriber
            {
                Email = address,
                Status = NewsletterSubscriber.StatusPending,
                Source = Short(source, 20),
                Token = NewToken(),
                CreatedAt = now,
            };
            _db.NewsletterSubscribers.Add(sub);
        }
        else if (sub.Status == NewsletterSubscriber.StatusActive)
            return;   // đã nhận tin rồi — không gửi gì thêm
        else if (sub.Status == NewsletterSubscriber.StatusUnsubscribed)
        {
            // Đăng ký lại sau khi hủy: phải xác nhận lại. Giữ nguyên mã để liên kết "Hủy nhận tin" trong thư cũ vẫn dùng được.
            sub.Status = NewsletterSubscriber.StatusPending;
            sub.Source = Short(source, 20);
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return;   // hai yêu cầu cùng lúc cho một email — bản kia đã lưu và lo việc gửi thư
        }

        if (sub.ConfirmSentAt is { } last && last > now.AddMinutes(-_options.ConfirmResendMinutes))
            return;   // vừa gửi thư xác nhận — không gửi dồn

        var hourAgo = now.AddHours(-1);
        if (await _db.NewsletterSubscribers.CountAsync(x => x.ConfirmSentAt > hourAgo) >= _options.ConfirmPerHourLimit)
        {
            _logger.LogWarning("Đã chạm giới hạn {Limit} thư xác nhận đăng ký/giờ — tạm không gửi.", _options.ConfirmPerHourLimit);
            return;
        }

        var (subject, html) = BuildConfirmMail(_mailOptions, Url(_mailOptions, $"Newsletter/Confirm?token={sub.Token}"));
        try
        {
            await _mail.SendAsync(new MailContent { To = sub.Email, Subject = subject, Html = html, Images = [Logo] });
            sub.ConfirmSentAt = now;
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Không báo lỗi cho người dùng (khỏi lộ thông tin); để trống ConfirmSentAt → lần đăng ký sau gửi lại.
            _logger.LogError(ex, "Không gửi được thư xác nhận đăng ký nhận tin #{Id}.", sub.Id);
        }
    }

    public static (string Subject, string Html) BuildConfirmMail(MailOptions o, string confirmUrl)
    {
        var rows =
            Hero(Pill("Đăng ký nhận tin"), "Xác nhận nhận thư ưu đãi",
                E("Cảm ơn bạn đã đăng ký nhận tin tại ichiE Shop! Bấm nút bên dưới để xác nhận — sau đó shop mới gửi cho bạn thư giới thiệu mô hình mới về, hàng Pre-order và mã giảm giá."))
            + Section(Button("Xác nhận đăng ký", confirmUrl), 22)
            + Section(Notice(E("Không phải bạn đăng ký? Cứ bỏ qua thư này — shop sẽ không gửi thư quảng cáo nào tới địa chỉ của bạn."), Tone.Orange), 22)
            + Section($"""<p style="margin:0;font:13px/1.6 {Font};color:{Muted}">Mỗi thư ưu đãi đều có liên kết <strong>Hủy nhận tin</strong> ở cuối thư, bạn dừng nhận bất cứ lúc nào.</p>""", 16);
        return ("Xác nhận đăng ký nhận tin ichiE Shop",
            Page(o, "Xác nhận đăng ký nhận tin", "Bấm xác nhận để nhận ưu đãi và sản phẩm mới từ ichiE Shop.", rows,
                "Bạn nhận thư này vì địa chỉ email này vừa được dùng để đăng ký nhận tin tại ichiE Shop."));
    }

    public async Task<NewsletterConfirmResultDto> ConfirmAsync(string token)
    {
        var sub = await FindByTokenAsync(token);
        if (sub is null) return new NewsletterConfirmResultDto { Result = NewsletterConfirmResultDto.Invalid };
        switch (sub.Status)
        {
            case NewsletterSubscriber.StatusActive:
                return new NewsletterConfirmResultDto { Result = NewsletterConfirmResultDto.AlreadyActive };
            case NewsletterSubscriber.StatusUnsubscribed:
                // Liên kết xác nhận cũ, người nhận đã hủy sau đó — muốn nhận lại thì đăng ký lại từ form.
                return new NewsletterConfirmResultDto { Result = NewsletterConfirmResultDto.Unsubscribed };
        }

        sub.Status = NewsletterSubscriber.StatusActive;
        sub.ConfirmedAt = Now;
        sub.UnsubscribedAt = null;
        await _db.SaveChangesAsync();
        return new NewsletterConfirmResultDto { Result = NewsletterConfirmResultDto.Confirmed };
    }

    public async Task<NewsletterSubscriptionDto?> GetSubscriptionAsync(string token)
    {
        var sub = await FindByTokenAsync(token);
        return sub is null ? null : new NewsletterSubscriptionDto { MaskedEmail = Mask(sub.Email), Status = sub.Status };
    }

    public async Task<bool> UnsubscribeAsync(string token)
    {
        var sub = await FindByTokenAsync(token);
        if (sub is null) return false;
        await MarkUnsubscribedAsync(sub);
        return true;
    }

    public async Task<bool> AdminUnsubscribeAsync(int id)
    {
        var sub = await _db.NewsletterSubscribers.FirstOrDefaultAsync(x => x.Id == id);
        if (sub is null) return false;
        await MarkUnsubscribedAsync(sub);
        return true;
    }

    private async Task MarkUnsubscribedAsync(NewsletterSubscriber sub)
    {
        if (sub.Status == NewsletterSubscriber.StatusUnsubscribed) return;
        sub.Status = NewsletterSubscriber.StatusUnsubscribed;
        sub.UnsubscribedAt = Now;
        await _db.SaveChangesAsync();
        // Thư chưa gửi của chiến dịch đang chạy: bộ gửi kiểm tra lại trạng thái trước khi gửi nên tự bỏ qua.
    }

    private async Task<NewsletterSubscriber?> FindByTokenAsync(string? token)
    {
        var t = token?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(t) || t.Length > 64) return null;
        return await _db.NewsletterSubscribers.FirstOrDefaultAsync(x => x.Token == t);
    }

    public async Task<PagedResult<NewsletterSubscriberDto>> GetSubscribersAsync(NewsletterSubscriberQueryParams query)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 200);
        var q = _db.NewsletterSubscribers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Status)) q = q.Where(x => x.Status == query.Status);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim().ToLowerInvariant();
            q = q.Where(x => x.Email.Contains(s));
        }

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new NewsletterSubscriberDto
            {
                Id = x.Id, Email = x.Email, Status = x.Status, Source = x.Source,
                CreatedAt = x.CreatedAt, ConfirmedAt = x.ConfirmedAt, UnsubscribedAt = x.UnsubscribedAt,
            })
            .ToListAsync();
        return new PagedResult<NewsletterSubscriberDto> { Items = items, Page = page, PageSize = size, TotalItems = total };
    }

    public async Task<NewsletterStatsDto> GetStatsAsync()
    {
        var counts = await _db.NewsletterSubscribers.AsNoTracking()
            .GroupBy(x => x.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        var since = Now.AddHours(-24);
        var sent = await _db.MailCampaignRecipients.CountAsync(r => r.Status == MailCampaignRecipient.StatusSent && r.SentAt > since);
        int Count(string s) => counts.FirstOrDefault(c => c.Key == s)?.Count ?? 0;
        return new NewsletterStatsDto
        {
            Active = Count(NewsletterSubscriber.StatusActive),
            Pending = Count(NewsletterSubscriber.StatusPending),
            Unsubscribed = Count(NewsletterSubscriber.StatusUnsubscribed),
            SentLast24h = sent,
            DailyLimit = _options.DailyLimit,
            SubjectLabel = _options.SubjectLabel,
        };
    }

    /// <summary>"rudeus@gmail.com" → "ru•••@gmail.com" — trang hủy nhận tin không lộ trọn địa chỉ.</summary>
    public static string Mask(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0) return "•••";
        var local = email[..at];
        var keep = local.Length <= 2 ? 1 : 2;
        return local[..keep] + "•••" + email[at..];
    }

    private static string Short(string? s, int max) =>
        string.IsNullOrWhiteSpace(s) ? "Footer" : (s.Length <= max ? s : s[..max]);
}
