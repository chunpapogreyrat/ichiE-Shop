using System.Text;
using static IchiEShop.Mail.MailLayout;

namespace IchiEShop.Mail;

/// <summary>Nội dung một thư giới thiệu sản phẩm / khuyến mãi.</summary>
public sealed class PromoMail
{
    public required string Title { get; init; }

    /// <summary>Nhãn nhỏ trên tiêu đề, vd "Hàng mới về", "Sale cuối tuần".</summary>
    public string? Eyebrow { get; init; }

    /// <summary>Đoạn dẫn (chữ thường, sẽ được mã hóa HTML).</summary>
    public string? Intro { get; init; }

    /// <summary>Dòng xem trước trong hộp thư. Để trống = <see cref="Intro"/>.</summary>
    public string? Preheader { get; init; }

    /// <summary>Ảnh banner ngang (tỉ lệ ~2:1) — <c>cid:…</c> hoặc URL công khai.</summary>
    public string? BannerSrc { get; init; }
    public string? BannerUrl { get; init; }

    /// <summary>Mã giảm giá nổi bật (tùy chọn) và một dòng điều kiện, vd "Giảm 10% cho đơn từ 1.000.000đ, hết hạn 31/12".</summary>
    public string? CouponCode { get; init; }
    public string? CouponNote { get; init; }

    public IReadOnlyList<PromoProduct> Products { get; init; } = Array.Empty<PromoProduct>();

    public string? CtaText { get; init; }
    public string? CtaUrl { get; init; }

    /// <summary>Liên kết hủy nhận tin — BẮT BUỘC khi gửi thư quảng cáo hàng loạt (Nghị định 91/2020 về chống thư rác).</summary>
    public string? UnsubscribeUrl { get; init; }
}

/// <summary>Một sản phẩm trong lưới. <see cref="OldPrice"/> lớn hơn <see cref="Price"/> thì hiện giá gạch và % giảm.</summary>
public sealed record PromoProduct(string Name, decimal Price, string Url)
{
    public string? ImageSrc { get; init; }
    public decimal? OldPrice { get; init; }

    /// <summary>Nhãn trên thẻ, vd "Pre-order", "Mới", "Hàng hiếm". Để trống mà có giảm giá thì tự hiện "-xx%".</summary>
    public string? Badge { get; init; }

    /// <summary>Dòng phụ dưới tên, vd hãng / series.</summary>
    public string? Caption { get; init; }
}

/// <summary>
/// Mẫu thư giới thiệu sản phẩm / khuyến mãi: banner, mã giảm giá, lưới sản phẩm 2 cột (1 cột trên điện thoại), nút kêu gọi.
/// Dùng chung khung <see cref="MailLayout"/> với thư đơn hàng để khách nhận ra ngay là thư của shop.
/// </summary>
public static class PromoMailTemplate
{
    public static string Build(MailOptions o, PromoMail m)
    {
        var rows = new StringBuilder();
        rows.Append(Hero(m.Eyebrow is null ? null : Pill(m.Eyebrow, Tone.Orange), m.Title,
            E(m.Intro?.Replace("\r\n", "\n")).Replace("\n", "<br>")));   // xuống dòng admin gõ giữ nguyên

        if (m.BannerSrc is not null)
        {
            var img = $"""<img src="{E(m.BannerSrc)}" width="536" alt="{E(m.Title)}" class="full" style="display:block;width:100%;max-width:536px;height:auto;border-radius:16px">""";
            rows.Append(Section(m.BannerUrl is null ? img : $"""<a href="{E(m.BannerUrl)}">{img}</a>""", 20));
        }

        if (!string.IsNullOrWhiteSpace(m.CouponCode))
            rows.Append(Section(Coupon(m.CouponCode, m.CouponNote), 20));

        if (m.Products.Count > 0)
            rows.Append(Section(Grid(m.Products), 22));

        if (m.CtaText is not null && m.CtaUrl is not null)
            rows.Append(Section(Button(m.CtaText, m.CtaUrl, Tone.Orange), 22, 4));

        var footer = "Bạn nhận thư này vì đã đăng ký nhận tin ưu đãi tại ichiE Shop.";
        if (m.UnsubscribeUrl is not null)
            footer += $"""<br><a href="{E(m.UnsubscribeUrl)}" style="color:{Faint};text-decoration:underline">Hủy nhận tin</a>""";

        return Page(o, m.Title, m.Preheader ?? m.Intro ?? m.Title, rows.ToString(), footer);
    }

    private static string Coupon(string code, string? note) =>
        $"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td align="center" style="border:2px dashed {Orange};border-radius:16px;background:#FFF9EE;padding:16px 14px;font-family:{Font}"><div style="font-size:12px;line-height:16px;font-weight:800;letter-spacing:.8px;text-transform:uppercase;color:#A85F00">Mã ưu đãi</div><div style="margin:6px 0 4px;font-size:26px;line-height:32px;font-weight:800;letter-spacing:4px;color:{Ink}">{E(code)}</div>{(note is null ? "" : $"""<div style="font-size:13px;line-height:19px;color:{Muted}">{E(note)}</div>""")}</td></tr></table>""";

    private static string Grid(IReadOnlyList<PromoProduct> products)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < products.Count; i += 2)
        {
            sb.Append("""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:12px"><tr>""");
            sb.Append($"""<td class="col gap" width="50%" valign="top" style="padding:0 6px 0 0">{Card(products[i])}</td>""");
            sb.Append(i + 1 < products.Count
                ? $"""<td class="col" width="50%" valign="top" style="padding:0 0 0 6px">{Card(products[i + 1])}</td>"""
                : """<td class="col hide-sm" width="50%" style="padding:0 0 0 6px">&nbsp;</td>""");
            sb.Append("</tr></table>");
        }
        return sb.ToString();
    }

    private static string Card(PromoProduct p)
    {
        var onSale = p.OldPrice is { } old && old > p.Price;
        var badge = p.Badge ?? (onSale ? $"-{Math.Round((1 - p.Price / p.OldPrice!.Value) * 100):0}%" : null);
        var image = p.ImageSrc is null
            ? $"""<div style="height:180px;background:{Bg}"></div>"""
            : $"""<a href="{E(p.Url)}"><img src="{E(p.ImageSrc)}" width="262" alt="{E(p.Name)}" class="full" style="display:block;width:100%;max-width:262px;height:auto;border-radius:15px 15px 0 0;background:{Bg}"></a>""";
        var price = $"""<span style="font-size:18px;line-height:24px;font-weight:800;color:{(onSale ? Red : Blue)}">{Money(p.Price)}</span>""";
        if (onSale)
            price += $"""&nbsp; <span style="font-size:13px;line-height:24px;color:{Faint};text-decoration:line-through">{Money(p.OldPrice!.Value)}</span>""";

        return $"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="border:1px solid {Line};border-radius:16px;background:#FFFFFF"><tr><td style="padding:0">{image}</td></tr><tr><td style="padding:12px 14px 14px;font-family:{Font}">{(badge is null ? "" : Pill(badge, onSale && p.Badge is null ? Tone.Red : Tone.Orange) + "<div style=\"height:8px;line-height:8px;font-size:0\">&nbsp;</div>")}<a href="{E(p.Url)}" style="display:block;font-size:15px;line-height:21px;font-weight:700;color:{Ink};text-decoration:none">{E(p.Name)}</a>{(p.Caption is null ? "" : $"""<div style="margin-top:2px;font-size:12px;line-height:17px;color:{Faint}">{E(p.Caption)}</div>""")}<div style="margin-top:8px">{price}</div><a href="{E(p.Url)}" style="display:inline-block;margin-top:10px;padding:8px 14px;border:1px solid {Blue};border-radius:10px;font-size:13px;line-height:16px;font-weight:800;color:{Blue};text-decoration:none">Xem chi tiết</a></td></tr></table>""";
    }
}
