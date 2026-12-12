using System.Globalization;
using System.Text.RegularExpressions;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Mail;
using IchiEShop.UserDirectory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static IchiEShop.Mail.MailLayout;

namespace IchiEShop.Services.Services;

/// <summary>
/// Thư báo khách "shop đã trả lời bình luận của bạn": có câu hỏi, câu trả lời và nút mở đúng cuộc trò chuyện. Chạy từ
/// consumer (<see cref="CommentReplyMailRequested"/> qua outbox) nên shop bấm gửi không phải chờ máy chủ thư.
/// </summary>
public class CommentReplyMailService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    private readonly IchiEShopDbContext _db;
    private readonly IMailSender _mail;
    private readonly ILogger<CommentReplyMailService> _logger;
    private readonly MailOptions _options;
    private readonly IMailImageSource? _images;

    public CommentReplyMailService(IchiEShopDbContext db, IMailSender mail, ILogger<CommentReplyMailService> logger,
        IOptions<MailOptions>? options = null, IMailImageSource? images = null)
    {
        _db = db;
        _mail = mail;
        _logger = logger;
        _options = options?.Value ?? new MailOptions();
        _images = images;
    }

    public async Task SendAsync(CommentReplyMailRequested request, CancellationToken ct = default)
    {
        // Đọc lại lúc gửi: shop vừa ẩn / xóa câu trả lời, khách vừa xóa câu hỏi, hay tài khoản vừa bị khóa thì thôi.
        var comments = _db.Set<ProductComment>().AsNoTracking();
        var reply = await comments.Include(c => c.Parent).FirstOrDefaultAsync(c => c.Id == request.ReplyId, ct);
        var question = await comments.FirstOrDefaultAsync(c => c.Id == request.QuestionId, ct);
        if (reply is not { Status: ProductCommentService.Approved, Parent.Status: ProductCommentService.Approved }
            || question is not { Status: ProductCommentService.Approved })
        {
            _logger.LogInformation("Bỏ thư báo trả lời bình luận {ReplyId}: bình luận đã ẩn hoặc đã xóa.", request.ReplyId);
            return;
        }

        var product = await _db.Set<CatalogProduct>().AsNoTracking().FirstOrDefaultAsync(p => p.Id == reply.ProductId, ct);
        var user = await _db.Set<UserAccount>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == question.UserId, ct);
        if (product is null || user is not { Status: "Active" } || string.IsNullOrWhiteSpace(user.Email))
        {
            _logger.LogInformation("Bỏ thư báo trả lời bình luận {ReplyId}: không có sản phẩm hoặc email nhận.", request.ReplyId);
            return;
        }

        var (src, image) = _images is null ? (null, null) : await _images.GetAsync(product.PrimaryImageUrl, "sp1", ct);

        await _mail.SendAsync(new MailContent
        {
            To = user.Email,
            Subject = $"ichiE Shop — Đã trả lời bình luận của bạn: {Shorten(product.Name, 60)}",
            Html = BuildBody(user, product, question, reply, src),
            Images = image is null ? [Logo] : [Logo, image],
        }, ct);
        _logger.LogInformation("Đã gửi thư báo trả lời bình luận {ReplyId} cho tài khoản {UserId}.", reply.Id, user.Id);
    }

    private string BuildBody(UserAccount user, CatalogProduct product, ProductComment question, ProductComment reply, string? imageSrc)
    {
        var hello = string.IsNullOrWhiteSpace(user.FullName)
            ? "Chào bạn"
            : $"Chào <b style=\"color:{Ink}\">{E(user.FullName.Trim())}</b>";
        var askedAt = question.CreatedAt.Add(VietnamOffset).ToString("HH:mm 'ngày' dd/MM/yyyy", CultureInfo.InvariantCulture);

        var rows =
            Hero(Pill("Có trả lời mới"), "Shop đã trả lời bạn", $"{hello}, shop vừa trả lời bình luận của bạn về sản phẩm này.")
            + Section(ProductRow(imageSrc, product.Name, $"Bạn bình luận lúc {askedAt}", string.Empty, last: true), 14)
            + Section(Bubble("Bạn viết", question.Content, Bg, Muted), 6)
            + Section(Bubble($"{ProductCommentService.ShopName} trả lời", reply.Content, SoftBlue, Blue), 10)
            + Section(Button("Xem và trả lời shop", Url(_options, $"Products/Detail?id={product.Id}#binh-luan-{reply.ParentId}")), 24);

        // Dòng xem trước trong hộp thư là chính câu trả lời: khách đọc được ngay mà chưa cần mở thư.
        var preheader = Shorten(Regex.Replace(reply.Content, @"\s+", " "), 140);
        var footer = $"Thư gửi tới {E(user.Email)} vì bạn đã bình luận trên website ichiE Shop.";
        return Page(_options, "Shop đã trả lời bình luận của bạn", preheader, rows, footer);
    }

    private static string Bubble(string who, string text, string background, string nameColor) =>
        $"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td style="background:{background};border-radius:14px;padding:14px 16px;font-family:{Font}"><div style="font-size:13px;line-height:18px;font-weight:800;color:{nameColor}">{E(who)}</div><div style="margin-top:4px;font-size:15px;line-height:23px;color:{Ink};word-break:break-word;overflow-wrap:anywhere">{E(text).ReplaceLineEndings("<br>")}</div></td></tr></table>""";

    /// <summary>Cắt ở ranh giới từ, thêm dấu "…" khi dài quá <paramref name="max"/> ký tự.</summary>
    private static string Shorten(string text, int max)
    {
        if (text.Length <= max) return text;
        var cut = text.LastIndexOf(' ', max - 1);
        return text[..(cut > max / 2 ? cut : max - 1)].TrimEnd() + "…";
    }
}
