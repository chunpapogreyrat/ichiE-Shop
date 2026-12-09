using System.Net;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Mail;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IchiEShop.Test.Services;

/// <summary>
/// Thư quảng cáo hàng loạt: đăng ký có xác nhận qua email, hủy nhận tin, chiến dịch và bộ gửi chạy nền — theo
/// Nghị định 91/2020 (đồng ý trước, nhãn [QC], tối đa 3 thư/24 giờ/địa chỉ, có cách từ chối trong mọi thư).
/// </summary>
public class NewsletterTests
{
    private const string Site = "https://shop.ichie.test";

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 9, 3, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
        public void Advance(TimeSpan by) => Now += by;
    }

    private sealed class RecordingMail : IMailSender
    {
        public List<MailContent> Sent { get; } = new();
        public Func<MailContent, Exception?>? Fail { get; set; }

        public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default) =>
            SendAsync(new MailContent { To = to, Subject = subject, Html = htmlBody }, ct);

        public Task SendAsync(MailContent mail, CancellationToken ct = default)
        {
            if (Fail?.Invoke(mail) is { } ex) throw ex;
            Sent.Add(mail);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeImages : IMailImageSource
    {
        public int Calls;
        public Task<(string? Src, InlineImage? Image)> GetAsync(string? url, string contentId, CancellationToken ct = default)
        {
            Interlocked.Increment(ref Calls);
            return Task.FromResult(url is null
                ? ((string?)null, (InlineImage?)null)
                : ($"cid:{contentId}", new InlineImage(contentId, [1, 2, 3], "image/jpeg")));
        }
    }

    private sealed class Env
    {
        public required TestDbContext Db { get; init; }
        public required RecordingMail Mail { get; init; }
        public required Clock Clock { get; init; }
        public required NewsletterOptions Options { get; init; }
        public required NewsletterService Newsletter { get; init; }
        public required MailCampaignService Campaigns { get; init; }
        public required MailCampaignSender Sender { get; init; }
        public required FakeImages Images { get; init; }
    }

    private static Env Setup(Action<NewsletterOptions>? configure = null)
    {
        var (db, _) = TestUnitOfWork.Create();
        var mail = new RecordingMail();
        var clock = new Clock();
        var options = new NewsletterOptions();
        configure?.Invoke(options);
        var mailOptions = Options.Create(new MailOptions { SiteUrl = Site });
        var newsOptions = Options.Create(options);
        var images = new FakeImages();
        var renderer = new MailCampaignRenderer(db, mailOptions, newsOptions, images);
        var cache = new MailCampaignRenderCache();
        return new Env
        {
            Db = db,
            Mail = mail,
            Clock = clock,
            Options = options,
            Images = images,
            Newsletter = new NewsletterService(db, mail, NullLogger<NewsletterService>.Instance, mailOptions, newsOptions, clock),
            Campaigns = new MailCampaignService(db, renderer, mail, NullLogger<MailCampaignService>.Instance, mailOptions, clock, null, cache),
            Sender = new MailCampaignSender(db, renderer, cache, mail, NullLogger<MailCampaignSender>.Instance, mailOptions, newsOptions, clock),
        };
    }

    private static NewsletterSubscriber AddSubscriber(Env env, string email, string status = NewsletterSubscriber.StatusActive)
    {
        var s = new NewsletterSubscriber
        {
            Email = email, Status = status, Source = "Footer", Token = NewsletterService.NewToken(),
            CreatedAt = env.Clock.Now.UtcDateTime,
        };
        env.Db.NewsletterSubscribers.Add(s);
        env.Db.SaveChanges();
        return s;
    }

    private static CatalogProduct AddProduct(Env env, string name, decimal price, decimal? sale = null, string? image = "assets/images/p.jpg")
    {
        var p = new CatalogProduct
        {
            Id = TestIds.Next(), Name = name, Slug = "p-" + Guid.NewGuid().ToString("N")[..6], SKU = "SKU-" + Guid.NewGuid().ToString("N")[..6],
            CategoryId = 1, Price = price, SalePrice = sale, StockQuantity = 5, PrimaryImageUrl = image, RowVersion = new byte[8],
        };
        env.Db.CatalogProducts.Add(p);
        env.Db.SaveChanges();
        return p;
    }

    private static SaveMailCampaignDto Content(params int[] productIds) => new()
    {
        Subject = "Gundam mới về tuần này",
        Eyebrow = "Hàng mới về",
        Title = "Mô hình mới cập bến",
        Intro = "Dòng 1\nDòng 2",
        CouponCode = "ichie10",
        CouponNote = "Giảm 10%",
        CtaText = "Xem ngay",
        CtaUrl = "/Products",
        ProductIds = productIds.ToList(),
    };

    private static string Decode(string html) => WebUtility.HtmlDecode(html);

    // ───────────────────────── đăng ký / xác nhận / hủy ─────────────────────────

    [Fact]
    public async Task Subscribe_creates_pending_and_sends_confirm_mail_to_normalized_address()
    {
        var env = Setup();

        await env.Newsletter.SubscribeAsync("  Khach.Moi@Gmail.com ");

        var sub = Assert.Single(env.Db.NewsletterSubscribers);
        Assert.Equal("khach.moi@gmail.com", sub.Email);
        Assert.Equal(NewsletterSubscriber.StatusPending, sub.Status);
        Assert.NotNull(sub.ConfirmSentAt);
        var mail = Assert.Single(env.Mail.Sent);
        Assert.Equal("khach.moi@gmail.com", mail.To);
        Assert.DoesNotContain("[QC]", mail.Subject);   // thư xác nhận không phải thư quảng cáo
        Assert.Contains($"{Site}/Newsletter/Confirm?token={sub.Token}", mail.Html);
    }

    [Fact]
    public async Task Subscribe_again_does_not_spam_confirm_mails_within_resend_window()
    {
        var env = Setup(o => o.ConfirmResendMinutes = 10);

        await env.Newsletter.SubscribeAsync("a@ichie.test");
        await env.Newsletter.SubscribeAsync("a@ichie.test");
        Assert.Single(env.Mail.Sent);

        env.Clock.Advance(TimeSpan.FromMinutes(11));
        await env.Newsletter.SubscribeAsync("a@ichie.test");
        Assert.Equal(2, env.Mail.Sent.Count);
        Assert.Single(env.Db.NewsletterSubscribers);
    }

    [Fact]
    public async Task Subscribe_when_already_active_sends_nothing()
    {
        var env = Setup();
        AddSubscriber(env, "a@ichie.test");

        await env.Newsletter.SubscribeAsync("A@ichie.test");

        Assert.Empty(env.Mail.Sent);
        Assert.Equal(NewsletterSubscriber.StatusActive, env.Db.NewsletterSubscribers.Single().Status);
    }

    [Fact]
    public async Task Hourly_cap_stops_confirm_mails_used_to_burn_quota()
    {
        var env = Setup(o => o.ConfirmPerHourLimit = 2);

        await env.Newsletter.SubscribeAsync("a@ichie.test");
        await env.Newsletter.SubscribeAsync("b@ichie.test");
        await env.Newsletter.SubscribeAsync("c@ichie.test");

        Assert.Equal(2, env.Mail.Sent.Count);
        Assert.Equal(3, env.Db.NewsletterSubscribers.Count());
    }

    [Fact]
    public async Task Smtp_failure_is_swallowed_and_can_be_retried()
    {
        var env = Setup();
        env.Mail.Fail = _ => new InvalidOperationException("smtp down");

        await env.Newsletter.SubscribeAsync("a@ichie.test");   // không ném lỗi ra ngoài

        Assert.Null(env.Db.NewsletterSubscribers.Single().ConfirmSentAt);
        env.Mail.Fail = null;
        await env.Newsletter.SubscribeAsync("a@ichie.test");
        Assert.Single(env.Mail.Sent);
    }

    [Fact]
    public async Task Confirm_activates_once_and_rejects_unknown_tokens()
    {
        var env = Setup();
        var sub = AddSubscriber(env, "a@ichie.test", NewsletterSubscriber.StatusPending);

        Assert.Equal(NewsletterConfirmResultDto.Confirmed, (await env.Newsletter.ConfirmAsync(sub.Token.ToUpperInvariant())).Result);
        Assert.Equal(NewsletterSubscriber.StatusActive, sub.Status);
        Assert.NotNull(sub.ConfirmedAt);
        Assert.Equal(NewsletterConfirmResultDto.AlreadyActive, (await env.Newsletter.ConfirmAsync(sub.Token)).Result);
        Assert.Equal(NewsletterConfirmResultDto.Invalid, (await env.Newsletter.ConfirmAsync("khong-dung")).Result);
        Assert.Equal(NewsletterConfirmResultDto.Invalid, (await env.Newsletter.ConfirmAsync("")).Result);
    }

    [Fact]
    public async Task Unsubscribe_then_old_confirm_link_does_not_resubscribe_but_form_does()
    {
        var env = Setup();
        var sub = AddSubscriber(env, "a@ichie.test");
        var token = sub.Token;

        Assert.True(await env.Newsletter.UnsubscribeAsync(token));
        Assert.Equal(NewsletterSubscriber.StatusUnsubscribed, sub.Status);
        Assert.NotNull(sub.UnsubscribedAt);
        Assert.Equal(NewsletterConfirmResultDto.Unsubscribed, (await env.Newsletter.ConfirmAsync(token)).Result);
        Assert.False(await env.Newsletter.UnsubscribeAsync("khong-dung"));

        await env.Newsletter.SubscribeAsync("a@ichie.test");
        Assert.Equal(NewsletterSubscriber.StatusPending, sub.Status);
        Assert.Equal(token, sub.Token);   // liên kết hủy trong thư cũ vẫn dùng được
        Assert.Single(env.Mail.Sent);
    }

    [Fact]
    public async Task Subscription_page_shows_masked_email_only()
    {
        var env = Setup();
        var sub = AddSubscriber(env, "rudeus@gmail.com");

        var info = await env.Newsletter.GetSubscriptionAsync(sub.Token);

        Assert.Equal("ru•••@gmail.com", info!.MaskedEmail);
        Assert.Null(await env.Newsletter.GetSubscriptionAsync("sai"));
        Assert.Equal("a•••@x.vn", NewsletterService.Mask("ab@x.vn"));
    }

    // ───────────────────────── chiến dịch ─────────────────────────

    [Fact]
    public async Task Create_strips_typed_label_and_validates_products_and_links()
    {
        var env = Setup();
        var p = AddProduct(env, "RG Nu Gundam", 900_000m);

        var dto = Content(p.Id);
        dto.Subject = "[QC] [qc] Gundam mới về";
        var c = await env.Campaigns.CreateAsync(dto, "admin-1");
        Assert.Equal("Gundam mới về", c.Subject);
        Assert.Equal("Draft", c.Status);
        Assert.Equal("ICHIE10", c.CouponCode);

        var tooMany = Content(Enumerable.Range(0, 7).Select(i => AddProduct(env, $"P{i}", 1000m).Id).ToArray());
        await Assert.ThrowsAsync<BusinessException>(() => env.Campaigns.CreateAsync(tooMany, null));

        var badLink = Content();
        badLink.CtaUrl = "javascript:alert(1)";
        await Assert.ThrowsAsync<BusinessException>(() => env.Campaigns.CreateAsync(badLink, null));
        badLink.CtaUrl = "//evil.example/x";
        await Assert.ThrowsAsync<BusinessException>(() => env.Campaigns.CreateAsync(badLink, null));

        await Assert.ThrowsAsync<BusinessException>(() => env.Campaigns.CreateAsync(Content(987654), null));
    }

    [Fact]
    public async Task Preview_has_label_products_prices_and_browser_viewable_images()
    {
        var env = Setup();
        var p = AddProduct(env, "HG Aerial", 500_000m, sale: 400_000m);

        var preview = await env.Campaigns.PreviewAsync(Content(p.Id));

        Assert.Equal("[QC] Gundam mới về tuần này", preview.Subject);
        var html = Decode(preview.Html);
        Assert.Contains("HG Aerial", html);
        Assert.Contains("400.000đ", html);
        Assert.Contains("500.000đ", html);   // giá gạch
        Assert.Contains("ICHIE10", html);
        Assert.Contains("Dòng 1<br>Dòng 2", html);
        Assert.Contains($"{Site}/Products/Detail/{p.Id}", html);
        Assert.Contains("Hủy nhận tin", html);
        Assert.DoesNotContain("cid:", preview.Html);
        Assert.Contains("data:image/jpeg;base64,", preview.Html);
    }

    [Fact]
    public async Task Start_snapshots_only_confirmed_subscribers_and_locks_editing()
    {
        var env = Setup();
        AddSubscriber(env, "a@ichie.test");
        AddSubscriber(env, "b@ichie.test");
        AddSubscriber(env, "pending@ichie.test", NewsletterSubscriber.StatusPending);
        AddSubscriber(env, "gone@ichie.test", NewsletterSubscriber.StatusUnsubscribed);
        var c = await env.Campaigns.CreateAsync(Content(), null);

        var started = await env.Campaigns.StartAsync(c.Id);

        Assert.Equal("Sending", started!.Status);
        Assert.Equal(2, started.TotalRecipients);
        Assert.Equal(2, started.Pending);
        Assert.Equal(new[] { "a@ichie.test", "b@ichie.test" }, env.Db.MailCampaignRecipients.Select(r => r.Email).OrderBy(x => x).ToArray());
        await Assert.ThrowsAsync<BusinessException>(() => env.Campaigns.UpdateAsync(c.Id, Content()));
        await Assert.ThrowsAsync<BusinessException>(() => env.Campaigns.DeleteAsync(c.Id));
        await Assert.ThrowsAsync<BusinessException>(() => env.Campaigns.StartAsync(c.Id));
    }

    [Fact]
    public async Task Start_without_confirmed_subscribers_is_refused()
    {
        var env = Setup();
        AddSubscriber(env, "pending@ichie.test", NewsletterSubscriber.StatusPending);
        var c = await env.Campaigns.CreateAsync(Content(), null);

        await Assert.ThrowsAsync<BusinessException>(() => env.Campaigns.StartAsync(c.Id));
        Assert.Equal("Draft", (await env.Campaigns.GetByIdAsync(c.Id))!.Status);
    }

    // ───────────────────────── bộ gửi chạy nền ─────────────────────────

    [Fact]
    public async Task Sender_sends_each_recipient_a_personal_labeled_mail_then_completes()
    {
        var env = Setup();
        var a = AddSubscriber(env, "a@ichie.test");
        var b = AddSubscriber(env, "b@ichie.test");
        var p = AddProduct(env, "MG Barbatos", 1_200_000m);
        var c = await env.Campaigns.CreateAsync(Content(p.Id), null);
        await env.Campaigns.StartAsync(c.Id);

        Assert.Equal(CampaignSendResult.Attempted, await env.Sender.SendNextAsync());
        Assert.Equal(CampaignSendResult.Attempted, await env.Sender.SendNextAsync());
        Assert.Equal(CampaignSendResult.Idle, await env.Sender.SendNextAsync());

        Assert.Equal(2, env.Mail.Sent.Count);
        foreach (var (mail, sub) in env.Mail.Sent.Zip(new[] { a, b }))
        {
            Assert.Equal(sub.Email, mail.To);
            Assert.StartsWith("[QC] ", mail.Subject);
            Assert.Contains($"/Newsletter/Unsubscribe?token={sub.Token}", mail.Html);
            Assert.DoesNotContain(MailCampaignRenderer.TokenPlaceholder, mail.Html);
            Assert.Equal($"<{Site}/Newsletter/OneClick?token={sub.Token}>", mail.Headers["List-Unsubscribe"]);
            Assert.Equal("List-Unsubscribe=One-Click", mail.Headers["List-Unsubscribe-Post"]);
            Assert.Contains(mail.Images, i => i.ContentId == MailLayout.LogoCid);
            Assert.Contains(mail.Images, i => i.ContentId == "sp1");
        }
        Assert.Equal(1, env.Images.Calls);   // dựng thư + tải ảnh MỘT lần cho cả chiến dịch

        var done = await env.Campaigns.GetByIdAsync(c.Id);
        Assert.Equal("Completed", done!.Status);
        Assert.Equal(2, done.Sent);
        Assert.NotNull(done.CompletedAt);
    }

    [Fact]
    public async Task Sender_skips_people_who_unsubscribed_after_the_campaign_started()
    {
        var env = Setup();
        var a = AddSubscriber(env, "a@ichie.test");
        var c = await env.Campaigns.CreateAsync(Content(), null);
        await env.Campaigns.StartAsync(c.Id);
        await env.Newsletter.UnsubscribeAsync(a.Token);

        Assert.Equal(CampaignSendResult.Skipped, await env.Sender.SendNextAsync());

        Assert.Empty(env.Mail.Sent);
        Assert.Equal(1, (await env.Campaigns.GetByIdAsync(c.Id))!.Skipped);
    }

    [Fact]
    public async Task Sender_never_sends_more_than_three_promos_per_address_per_day()
    {
        var env = Setup();
        var a = AddSubscriber(env, "a@ichie.test");
        var now = env.Clock.Now.UtcDateTime;
        // Ba thư quảng cáo đã gửi trong 24 giờ qua (từ các chiến dịch khác).
        for (var i = 0; i < 3; i++)
        {
            var old = new MailCampaign { Subject = $"Cũ {i}", Title = "Cũ", Status = MailCampaign.StatusCompleted, CreatedAt = now };
            old.Recipients.Add(new MailCampaignRecipient
            {
                SubscriberId = a.Id, Email = a.Email, Status = MailCampaignRecipient.StatusSent, SentAt = now.AddHours(-20 + i),
            });
            env.Db.MailCampaigns.Add(old);
        }
        env.Db.SaveChanges();
        var c = await env.Campaigns.CreateAsync(Content(), null);
        await env.Campaigns.StartAsync(c.Id);

        Assert.Equal(CampaignSendResult.Skipped, await env.Sender.SendNextAsync());
        Assert.Empty(env.Mail.Sent);
        var r = env.Db.MailCampaignRecipients.Single(x => x.CampaignId == c.Id);
        Assert.Equal(MailCampaignRecipient.StatusPending, r.Status);
        Assert.Equal(now.AddHours(-20).AddHours(24).AddMinutes(1), r.NextAttemptAt);   // khi thư cũ nhất ra khỏi cửa sổ 24 giờ

        Assert.Equal(CampaignSendResult.Idle, await env.Sender.SendNextAsync());   // chưa tới giờ
        Assert.Equal("Sending", (await env.Campaigns.GetByIdAsync(c.Id))!.Status);

        env.Clock.Advance(TimeSpan.FromHours(4) + TimeSpan.FromMinutes(2));
        Assert.Equal(CampaignSendResult.Attempted, await env.Sender.SendNextAsync());
        Assert.Single(env.Mail.Sent);
    }

    [Fact]
    public async Task Sender_respects_the_shop_wide_daily_limit()
    {
        var env = Setup(o => o.DailyLimit = 1);
        AddSubscriber(env, "a@ichie.test");
        AddSubscriber(env, "b@ichie.test");
        var c = await env.Campaigns.CreateAsync(Content(), null);
        await env.Campaigns.StartAsync(c.Id);

        Assert.Equal(CampaignSendResult.Attempted, await env.Sender.SendNextAsync());
        Assert.Equal(CampaignSendResult.Throttled, await env.Sender.SendNextAsync());
        Assert.Single(env.Mail.Sent);

        env.Clock.Advance(TimeSpan.FromHours(24) + TimeSpan.FromMinutes(1));
        Assert.Equal(CampaignSendResult.Attempted, await env.Sender.SendNextAsync());
        Assert.Equal(2, env.Mail.Sent.Count);
    }

    [Fact]
    public async Task Sender_retries_with_backoff_then_marks_failed()
    {
        var env = Setup(o => o.MaxAttempts = 2);
        AddSubscriber(env, "a@ichie.test");
        var c = await env.Campaigns.CreateAsync(Content(), null);
        await env.Campaigns.StartAsync(c.Id);
        env.Mail.Fail = _ => new InvalidOperationException("550 mailbox unavailable");

        Assert.Equal(CampaignSendResult.Attempted, await env.Sender.SendNextAsync());
        var r = env.Db.MailCampaignRecipients.Single();
        Assert.Equal(MailCampaignRecipient.StatusPending, r.Status);
        Assert.Equal(1, r.Attempts);
        Assert.Equal(env.Clock.Now.UtcDateTime.AddMinutes(5), r.NextAttemptAt);

        env.Clock.Advance(TimeSpan.FromMinutes(6));
        Assert.Equal(CampaignSendResult.Attempted, await env.Sender.SendNextAsync());
        Assert.Equal(MailCampaignRecipient.StatusFailed, r.Status);
        Assert.Contains("550", r.Error);

        Assert.Equal(CampaignSendResult.Idle, await env.Sender.SendNextAsync());
        var done = await env.Campaigns.GetByIdAsync(c.Id);
        Assert.Equal("Completed", done!.Status);
        Assert.Equal(1, done.Failed);
    }

    [Fact]
    public async Task Sender_pauses_on_gmail_quota_errors_without_burning_attempts()
    {
        var env = Setup();
        AddSubscriber(env, "a@ichie.test");
        var c = await env.Campaigns.CreateAsync(Content(), null);
        await env.Campaigns.StartAsync(c.Id);
        env.Mail.Fail = _ => new InvalidOperationException("5.4.5 Daily user sending limit exceeded");

        Assert.Equal(CampaignSendResult.Throttled, await env.Sender.SendNextAsync());

        var r = env.Db.MailCampaignRecipients.Single();
        Assert.Equal(MailCampaignRecipient.StatusPending, r.Status);
        Assert.Equal(0, r.Attempts);
        Assert.Equal(env.Clock.Now.UtcDateTime.AddHours(1), r.NextAttemptAt);
    }

    [Fact]
    public async Task Cancel_stops_remaining_mails_and_recover_returns_stuck_rows()
    {
        var env = Setup();
        AddSubscriber(env, "a@ichie.test");
        AddSubscriber(env, "b@ichie.test");
        var c = await env.Campaigns.CreateAsync(Content(), null);
        await env.Campaigns.StartAsync(c.Id);
        await env.Sender.SendNextAsync();

        var cancelled = await env.Campaigns.CancelAsync(c.Id);

        Assert.Equal("Cancelled", cancelled!.Status);
        Assert.Equal(1, cancelled.Sent);
        Assert.Equal(1, cancelled.Skipped);
        Assert.Equal(CampaignSendResult.Idle, await env.Sender.SendNextAsync());
        Assert.Single(env.Mail.Sent);
        await Assert.ThrowsAsync<BusinessException>(() => env.Campaigns.CancelAsync(c.Id));

        // Dòng kẹt "Sending" (tiến trình chết giữa chừng) được trả về hàng chờ.
        var stuck = env.Db.MailCampaignRecipients.First();
        stuck.Status = MailCampaignRecipient.StatusSending;
        stuck.ClaimedAt = env.Clock.Now.UtcDateTime.AddMinutes(-11);
        env.Db.SaveChanges();
        Assert.Equal(1, await env.Sender.RecoverStuckAsync());
        Assert.Equal(MailCampaignRecipient.StatusPending, stuck.Status);
    }

    [Fact]
    public async Task Stats_count_subscribers_and_promos_sent_in_last_24_hours()
    {
        var env = Setup(o => o.DailyLimit = 300);
        AddSubscriber(env, "a@ichie.test");
        AddSubscriber(env, "p@ichie.test", NewsletterSubscriber.StatusPending);
        AddSubscriber(env, "u@ichie.test", NewsletterSubscriber.StatusUnsubscribed);
        var c = await env.Campaigns.CreateAsync(Content(), null);
        await env.Campaigns.StartAsync(c.Id);
        await env.Sender.SendNextAsync();

        var stats = await env.Newsletter.GetStatsAsync();

        Assert.Equal((1, 1, 1, 1, 300, "[QC]"),
            (stats.Active, stats.Pending, stats.Unsubscribed, stats.SentLast24h, stats.DailyLimit, stats.SubjectLabel));
        var page = await env.Newsletter.GetSubscribersAsync(new NewsletterSubscriberQueryParams { Search = "P@ICHIE" });
        Assert.Equal("p@ichie.test", Assert.Single(page.Items).Email);
    }
}
