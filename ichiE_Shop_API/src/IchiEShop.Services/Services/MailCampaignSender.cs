using IchiEShop.Application.Common;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

public enum CampaignSendResult
{
    /// <summary>Không còn thư nào tới lượt.</summary>
    Idle,
    /// <summary>Đã gọi máy chủ thư (thành công hoặc lỗi) → nghỉ giãn cách rồi mới gửi thư sau.</summary>
    Attempted,
    /// <summary>Xử lý xong một dòng mà không gửi (người nhận đã hủy, chờ vì đủ 3 thư/24 giờ…) → làm tiếp ngay.</summary>
    Skipped,
    /// <summary>Chạm hạn mức ngày (của shop hoặc của Gmail) → nghỉ lâu.</summary>
    Throttled,
}

/// <summary>
/// Gửi MỘT thư quảng cáo mỗi lần gọi, theo đúng luật:
/// <list type="bullet">
/// <item>tiêu đề có nhãn [QC] ở đầu, thư có liên kết + header hủy nhận tin riêng từng người (Nghị định 91/2020);</item>
/// <item>một địa chỉ không quá <see cref="NewsletterOptions.MaxPerSubscriberPerDay"/> thư/24 giờ — quá thì hoãn tới khi đủ giờ;</item>
/// <item>cả shop không quá <see cref="NewsletterOptions.DailyLimit"/> thư/24 giờ (Gmail cá nhân ~500 thư/ngày).</item>
/// </list>
/// "Giành" dòng bằng concurrency token nên nhiều bản Core chạy cùng lúc cũng không gửi trùng.
/// </summary>
public class MailCampaignSender
{
    /// <summary>Dòng kẹt ở "Sending" quá lâu (tiến trình chết giữa chừng) thì trả về hàng chờ.</summary>
    public static readonly TimeSpan StuckAfter = TimeSpan.FromMinutes(10);

    private readonly IchiEShopDbContext _db;
    private readonly MailCampaignRenderer _renderer;
    private readonly MailCampaignRenderCache _cache;
    private readonly IMailSender _mail;
    private readonly MailOptions _mailOptions;
    private readonly NewsletterOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<MailCampaignSender> _logger;

    public MailCampaignSender(IchiEShopDbContext db, MailCampaignRenderer renderer, MailCampaignRenderCache cache,
        IMailSender mail, ILogger<MailCampaignSender> logger, IOptions<MailOptions>? mailOptions = null,
        IOptions<NewsletterOptions>? options = null, TimeProvider? time = null)
    {
        _db = db;
        _renderer = renderer;
        _cache = cache;
        _mail = mail;
        _logger = logger;
        _mailOptions = mailOptions?.Value ?? new MailOptions();
        _options = options?.Value ?? new NewsletterOptions();
        _time = time ?? TimeProvider.System;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task<int> RecoverStuckAsync(CancellationToken ct = default)
    {
        var before = Now - StuckAfter;
        var stuck = await _db.MailCampaignRecipients
            .Where(r => r.Status == MailCampaignRecipient.StatusSending && r.ClaimedAt < before).ToListAsync(ct);
        foreach (var r in stuck) r.Status = MailCampaignRecipient.StatusPending;
        if (stuck.Count > 0)
        {
            await _db.SaveChangesAsync(ct);
            _logger.LogWarning("Trả {Count} thư quảng cáo bị kẹt về hàng chờ.", stuck.Count);
        }
        return stuck.Count;
    }

    public async Task<CampaignSendResult> SendNextAsync(CancellationToken ct = default)
    {
        var now = Now;
        var dayAgo = now.AddHours(-24);
        var sentToday = await _db.MailCampaignRecipients
            .CountAsync(r => r.Status == MailCampaignRecipient.StatusSent && r.SentAt > dayAgo, ct);
        if (sentToday >= _options.DailyLimit) return CampaignSendResult.Throttled;

        var next = await _db.MailCampaignRecipients
            .Where(r => r.Status == MailCampaignRecipient.StatusPending
                        && r.Campaign.Status == MailCampaign.StatusSending
                        && (r.NextAttemptAt == null || r.NextAttemptAt <= now))
            .OrderBy(r => r.CampaignId).ThenBy(r => r.Id)
            .FirstOrDefaultAsync(ct);
        if (next is null)
        {
            await CompleteFinishedAsync(ct);
            return CampaignSendResult.Idle;
        }

        // Giành dòng: UPDATE … WHERE Status = 'Pending' — bản Core khác giành trước thì bỏ qua.
        next.Status = MailCampaignRecipient.StatusSending;
        next.ClaimedAt = now;
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return CampaignSendResult.Skipped;
        }

        var sub = await _db.NewsletterSubscribers.AsNoTracking()
            .Where(s => s.Id == next.SubscriberId)
            .Select(s => new { s.Status, s.Token })
            .FirstOrDefaultAsync(ct);
        if (sub is null || sub.Status != NewsletterSubscriber.StatusActive)
            return await FinishAsync(next, MailCampaignRecipient.StatusSkipped, "Người nhận đã hủy nhận tin.", CampaignSendResult.Skipped);

        // Không quá N thư quảng cáo / địa chỉ / 24 giờ: hoãn tới lúc thư cũ nhất trong số đó ra khỏi cửa sổ 24 giờ.
        var recent = await _db.MailCampaignRecipients.AsNoTracking()
            .Where(r => r.SubscriberId == next.SubscriberId && r.Status == MailCampaignRecipient.StatusSent && r.SentAt > dayAgo)
            .Select(r => r.SentAt!.Value).OrderBy(t => t).ToListAsync(ct);
        var max = Math.Max(1, _options.MaxPerSubscriberPerDay);
        if (recent.Count >= max)
        {
            next.NextAttemptAt = recent[recent.Count - max].AddHours(24).AddMinutes(1);
            return await FinishAsync(next, MailCampaignRecipient.StatusPending, null, CampaignSendResult.Skipped);
        }

        var campaignId = next.CampaignId;
        var rendered = await _cache.GetOrRenderAsync(campaignId, now, async () =>
        {
            var c = await _db.MailCampaigns.AsNoTracking().FirstOrDefaultAsync(x => x.Id == campaignId, ct);
            return c is null ? null : await _renderer.RenderAsync(MailCampaignRenderer.ContentOf(c), ct: ct);
        });
        if (rendered is null)
            return await FinishAsync(next, MailCampaignRecipient.StatusSkipped, "Không tìm thấy chiến dịch.", CampaignSendResult.Skipped);

        next.Attempts++;
        try
        {
            await _mail.SendAsync(new MailContent
            {
                To = next.Email,
                Subject = rendered.Subject,
                Html = rendered.Html.Replace(MailCampaignRenderer.TokenPlaceholder, sub.Token),
                Images = rendered.Images,
                Headers = new Dictionary<string, string>
                {
                    ["List-Unsubscribe"] = $"<{MailCampaignRenderer.OneClickUrl(_mailOptions, sub.Token)}>",
                    ["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click",
                },
            }, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            next.Attempts--;
            return await FinishAsync(next, MailCampaignRecipient.StatusPending, null, CampaignSendResult.Idle);
        }
        catch (Exception ex)
        {
            if (IsQuotaError(ex))
            {
                // Gmail báo hết hạn mức ngày: không tính là một lần thử, để 1 giờ sau gửi tiếp.
                next.Attempts--;
                next.NextAttemptAt = Now.AddHours(1);
                _logger.LogWarning("Máy chủ thư báo hết hạn mức gửi — tạm dừng thư quảng cáo: {Error}", ex.Message);
                return await FinishAsync(next, MailCampaignRecipient.StatusPending, Short(ex.Message), CampaignSendResult.Throttled);
            }

            _logger.LogWarning(ex, "Gửi thư quảng cáo chiến dịch #{Campaign} tới người nhận #{Recipient} lỗi (lần {Attempt}).",
                campaignId, next.Id, next.Attempts);
            if (next.Attempts >= _options.MaxAttempts)
                return await FinishAsync(next, MailCampaignRecipient.StatusFailed, Short(ex.Message), CampaignSendResult.Attempted);
            next.NextAttemptAt = Now.AddMinutes(5 * next.Attempts);
            return await FinishAsync(next, MailCampaignRecipient.StatusPending, Short(ex.Message), CampaignSendResult.Attempted);
        }

        next.SentAt = Now;
        return await FinishAsync(next, MailCampaignRecipient.StatusSent, null, CampaignSendResult.Attempted);
    }

    /// <summary>Lưu kết quả — KHÔNG theo token hủy: thư đã gửi rồi mà không ghi lại thì lần sau gửi trùng.</summary>
    private async Task<CampaignSendResult> FinishAsync(MailCampaignRecipient r, string status, string? error, CampaignSendResult result)
    {
        r.Status = status;
        r.Error = error;
        await _db.SaveChangesAsync(CancellationToken.None);
        return result;
    }

    private async Task CompleteFinishedAsync(CancellationToken ct)
    {
        var done = await _db.MailCampaigns
            .Where(c => c.Status == MailCampaign.StatusSending
                        && !c.Recipients.Any(r => r.Status == MailCampaignRecipient.StatusPending
                                                  || r.Status == MailCampaignRecipient.StatusSending))
            .ToListAsync(ct);
        if (done.Count == 0) return;
        foreach (var c in done)
        {
            c.Status = MailCampaign.StatusCompleted;
            c.CompletedAt = Now;
            _cache.Remove(c.Id);
        }
        try
        {
            await _db.SaveChangesAsync(ct);
            foreach (var c in done) _logger.LogInformation("Chiến dịch thư quảng cáo #{Id} đã gửi xong.", c.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();   // bản Core khác vừa chốt — lần sau tự đúng
        }
    }

    private static bool IsQuotaError(Exception ex)
    {
        var m = ex.Message;
        return m.Contains("5.4.5", StringComparison.Ordinal)
               || m.Contains("quota", StringComparison.OrdinalIgnoreCase)
               || m.Contains("sending limit", StringComparison.OrdinalIgnoreCase);
    }

    private static string Short(string s) => s.Length <= 300 ? s : s[..300];
}

/// <summary>
/// Vòng lặp chạy nền trong Core: mỗi nhịp lấy một <see cref="MailCampaignSender"/> (scope riêng) gửi một thư, nghỉ
/// <see cref="NewsletterOptions.SendIntervalMs"/> giữa hai thư; rảnh thì 10 giây hỏi một lần (bấm gửi là đánh thức ngay).
/// </summary>
public sealed class MailCampaignWorker : BackgroundService
{
    private static readonly TimeSpan IdlePoll = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ThrottledPause = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RecoverEvery = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopes;
    private readonly MailCampaignSignal _signal;
    private readonly NewsletterOptions _options;
    private readonly ILogger<MailCampaignWorker> _logger;

    public MailCampaignWorker(IServiceScopeFactory scopes, MailCampaignSignal signal, IOptions<NewsletterOptions> options,
        ILogger<MailCampaignWorker> logger)
    {
        _scopes = scopes;
        _signal = signal;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.WorkerEnabled) return;
        var lastRecover = DateTime.MinValue;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);   // để cơ sở dữ liệu / RabbitMQ khởi động xong
            while (!stoppingToken.IsCancellationRequested)
            {
                TimeSpan pause;
                try
                {
                    using var scope = _scopes.CreateScope();
                    var sender = scope.ServiceProvider.GetRequiredService<MailCampaignSender>();
                    if (DateTime.UtcNow - lastRecover > RecoverEvery)
                    {
                        await sender.RecoverStuckAsync(stoppingToken);
                        lastRecover = DateTime.UtcNow;
                    }
                    pause = await sender.SendNextAsync(stoppingToken) switch
                    {
                        CampaignSendResult.Attempted => TimeSpan.FromMilliseconds(Math.Max(200, _options.SendIntervalMs)),
                        CampaignSendResult.Skipped => TimeSpan.Zero,
                        CampaignSendResult.Throttled => ThrottledPause,
                        _ => IdlePoll,
                    };
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(ex, "Bộ gửi thư quảng cáo gặp lỗi — thử lại sau 30 giây.");
                    pause = TimeSpan.FromSeconds(30);
                }

                if (pause == IdlePoll) await _signal.WaitAsync(pause, stoppingToken);
                else if (pause > TimeSpan.Zero) await Task.Delay(pause, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // tắt ứng dụng
        }
    }
}
