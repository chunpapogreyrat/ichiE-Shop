using System.Collections.Concurrent;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using static IchiEShop.Mail.MailLayout;

namespace IchiEShop.Services.Services;

/// <summary>Thư quảng cáo đã dựng sẵn: tiêu đề có nhãn [QC], HTML (còn chỗ trống cho mã hủy nhận tin), ảnh gắn kèm.</summary>
public sealed record RenderedCampaign(string Subject, string Html, IReadOnlyList<InlineImage> Images);

/// <summary>
/// Dựng nội dung chiến dịch thành thư bằng <see cref="PromoMailTemplate"/>: lấy tên/giá/ảnh sản phẩm từ bản sao Catalog,
/// gắn ảnh vào thư. Dùng chung cho xem trước, gửi thử và bộ gửi chạy nền.
/// </summary>
public class MailCampaignRenderer
{
    /// <summary>Chỗ trống trong liên kết "Hủy nhận tin" — bộ gửi thay bằng mã riêng của từng người nhận.</summary>
    public const string TokenPlaceholder = "__ICHIE_UNSUB_TOKEN__";

    private readonly IchiEShopDbContext _db;
    private readonly MailOptions _mail;
    private readonly NewsletterOptions _options;
    private readonly IMailImageSource? _images;

    public MailCampaignRenderer(IchiEShopDbContext db, IOptions<MailOptions>? mail = null,
        IOptions<NewsletterOptions>? options = null, IMailImageSource? images = null)
    {
        _db = db;
        _mail = mail?.Value ?? new MailOptions();
        _options = options?.Value ?? new NewsletterOptions();
        _images = images;
    }

    /// <summary>Tiêu đề đã gắn nhãn quảng cáo ở đầu (Nghị định 91/2020).</summary>
    public string LabeledSubject(string subject) => $"{_options.SubjectLabel} {StripLabel(subject)}";

    /// <summary>Bỏ nhãn [QC]/[AD] admin lỡ gõ sẵn để không thành "[QC] [QC] …".</summary>
    public static string StripLabel(string subject)
    {
        var s = subject.Trim();
        while (s.StartsWith("[QC]", StringComparison.OrdinalIgnoreCase) || s.StartsWith("[AD]", StringComparison.OrdinalIgnoreCase))
            s = s[4..].TrimStart();
        return s;
    }

    public static string UnsubscribePageUrl(MailOptions o, string token) => Url(o, $"Newsletter/Unsubscribe?token={token}");

    /// <summary>Địa chỉ Gmail/Outlook gọi khi khách bấm "Hủy đăng ký" cạnh tên người gửi (RFC 8058, POST không cần đăng nhập).</summary>
    public static string OneClickUrl(MailOptions o, string token) => Url(o, $"Newsletter/OneClick?token={token}");

    public static SaveMailCampaignDto ContentOf(MailCampaign c) => new()
    {
        Subject = c.Subject,
        Eyebrow = c.Eyebrow,
        Title = c.Title,
        Intro = c.Intro,
        CouponCode = c.CouponCode,
        CouponNote = c.CouponNote,
        CtaText = c.CtaText,
        CtaUrl = c.CtaUrl,
        ProductIds = ParseIds(c.ProductIds),
    };

    public static List<int> ParseIds(string? csv) => string.IsNullOrWhiteSpace(csv)
        ? new List<int>()
        : csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => int.TryParse(x, out var id) ? id : 0).Where(id => id > 0).Distinct().ToList();

    /// <summary>Dựng thư. <paramref name="unsubscribeUrl"/> null = liên kết hủy có chỗ trống <see cref="TokenPlaceholder"/>.</summary>
    public async Task<RenderedCampaign> RenderAsync(SaveMailCampaignDto c, string? unsubscribeUrl = null, CancellationToken ct = default)
    {
        var ids = c.ProductIds.Where(id => id > 0).Distinct().Take(NewsletterOptions.MaxProducts).ToList();
        var rows = ids.Count == 0
            ? new List<CatalogProduct>()
            : await _db.CatalogProducts.AsNoTracking().Where(p => ids.Contains(p.Id) && !p.IsDeleted).ToListAsync(ct);
        var products = ids.Select(id => rows.FirstOrDefault(p => p.Id == id)).OfType<CatalogProduct>().ToList();

        var images = new List<InlineImage> { Logo };
        var cards = new List<PromoProduct>();
        for (var i = 0; i < products.Count; i++)
        {
            var p = products[i];
            string? src = null;
            if (_images is not null)
            {
                var (s, img) = await _images.GetAsync(p.PrimaryImageUrl, $"sp{i + 1}", ct);
                src = s;
                if (img is not null) images.Add(img);
            }
            else if (!string.IsNullOrWhiteSpace(p.PrimaryImageUrl))
                src = HttpMailImageSource.PublicUrl(_mail, p.PrimaryImageUrl);

            var (price, oldPrice) = Prices(p);
            cards.Add(new PromoProduct(p.Name, price, Url(_mail, $"Products/Detail/{p.Id}"))
            {
                ImageSrc = src,
                OldPrice = oldPrice,
                Caption = Caption(p),
            });
        }

        var html = PromoMailTemplate.Build(_mail, new PromoMail
        {
            Title = c.Title.Trim(),
            Eyebrow = Blank(c.Eyebrow),
            Intro = Blank(c.Intro),
            CouponCode = Blank(c.CouponCode)?.ToUpperInvariant(),
            CouponNote = Blank(c.CouponNote),
            Products = cards,
            CtaText = Blank(c.CtaText) ?? "Mua sắm ngay",
            CtaUrl = CtaLink(_mail, c.CtaUrl),
            UnsubscribeUrl = unsubscribeUrl ?? UnsubscribePageUrl(_mail, TokenPlaceholder),
        });
        return new RenderedCampaign(LabeledSubject(c.Subject), html, images);
    }

    /// <summary>Giá bán + giá gạch: ưu tiên giá khuyến mãi (như thẻ sản phẩm trên web).</summary>
    public static (decimal Price, decimal? OldPrice) Prices(CatalogProduct p)
    {
        if (p.SalePrice is { } sale && sale > 0 && sale < p.Price) return (sale, p.Price);
        return (p.Price, p.OldPrice is { } old && old > p.Price ? old : null);
    }

    private static string? Caption(CatalogProduct p)
    {
        var parts = new[] { p.Grade, p.Scale }.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
        var text = parts.Length == 0 ? null : string.Join(" · ", parts);
        return p.IsPreOrder ? (text is null ? "Pre-order" : text + " · Pre-order") : text;
    }

    /// <summary>Nút bấm: đường dẫn trong shop ("/Products?…") hoặc địa chỉ http(s); trống = trang sản phẩm.</summary>
    public static string CtaLink(MailOptions o, string? url)
    {
        var u = Blank(url);
        if (u is null) return Url(o, "Products");
        return IsAbsoluteHttp(u) ? u : Url(o, u);
    }

    public static bool IsValidCtaUrl(string? url)
    {
        var u = Blank(url);
        if (u is null) return true;
        if (u.StartsWith('/') && !u.StartsWith("//") && !u.Contains('\\')) return true;
        return IsAbsoluteHttp(u);
    }

    private static bool IsAbsoluteHttp(string u) =>
        Uri.TryCreate(u, UriKind.Absolute, out var abs) && (abs.Scheme == Uri.UriSchemeHttps || abs.Scheme == Uri.UriSchemeHttp);

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>HTML xem được ngay trên trình duyệt (ảnh cid: → data URI).</summary>
    public static string ToBrowserHtml(RenderedCampaign mail)
    {
        var html = mail.Html;
        foreach (var image in mail.Images)
            html = html.Replace($"cid:{image.ContentId}\"", $"data:{image.MediaType};base64,{Convert.ToBase64String(image.Data)}\"");
        return html;
    }
}

/// <summary>
/// Giữ thư đã dựng của chiến dịch đang gửi (singleton) — dựng + tải ảnh MỘT lần cho cả nghìn người nhận, làm mới sau
/// <see cref="Lifetime"/> để giá sản phẩm không quá cũ.
/// </summary>
public sealed class MailCampaignRenderCache
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
    private readonly ConcurrentDictionary<int, (DateTime At, RenderedCampaign Mail)> _items = new();

    public async Task<RenderedCampaign?> GetOrRenderAsync(int campaignId, DateTime now, Func<Task<RenderedCampaign?>> render)
    {
        if (_items.TryGetValue(campaignId, out var hit) && now - hit.At < Lifetime) return hit.Mail;
        var mail = await render();
        if (mail is null) _items.TryRemove(campaignId, out _);
        else _items[campaignId] = (now, mail);
        return mail;
    }

    public void Remove(int campaignId) => _items.TryRemove(campaignId, out _);
}

/// <summary>Đánh thức bộ gửi ngay khi admin bấm gửi (khỏi chờ hết nhịp nghỉ).</summary>
public sealed class MailCampaignSignal
{
    private readonly SemaphoreSlim _signal = new(0, 1);

    public void Wake()
    {
        try { _signal.Release(); }
        catch (SemaphoreFullException) { }
    }

    public Task WaitAsync(TimeSpan timeout, CancellationToken ct) => _signal.WaitAsync(timeout, ct);
}
