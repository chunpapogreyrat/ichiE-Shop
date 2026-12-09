using System.Globalization;
using System.Net;
using System.Text;

namespace IchiEShop.Mail;

/// <summary>
/// Bộ khung giao diện dùng chung cho MỌI thư của shop (đơn hàng, mã OTP, thư giới thiệu sản phẩm): đầu thư có logo,
/// thẻ nội dung bo góc, khối hỗ trợ và chân thư — cùng bảng màu website (<c>assets/css/tokens.css</c>).
/// <para>Viết theo kiểu thư điện tử: bảng lồng nhau + style nội tuyến (Gmail, Outlook bỏ CSS ngoài, flexbox, biến CSS).
/// Khung rộng tối đa 600px, màn hình hẹp thì các cột (<c>class="col"</c>) xếp chồng.</para>
/// </summary>
public static class MailLayout
{
    // Bảng màu website
    public const string Blue = "#185FA5";
    public const string BlueLight = "#378ADD";
    public const string BlueDark = "#0C447C";
    public const string Orange = "#EF9F27";
    public const string Green = "#1D9E75";
    public const string Red = "#C8372D";
    public const string Bg = "#F5F8FC";
    public const string Ink = "#1F2733";
    public const string Muted = "#5F6B7A";
    public const string Faint = "#8A96A6";
    public const string Line = "#E3EAF3";
    public const string SoftBlue = "#E6F1FB";
    public const string Font = "'Segoe UI',Roboto,'Helvetica Neue',Arial,sans-serif";

    /// <summary>Mã ảnh logo gắn trong thư — mọi thư dựng bằng <see cref="Page"/> phải kèm <see cref="Logo"/>.</summary>
    public const string LogoCid = "ichie-logo";

    public static InlineImage Logo => MailAssets.Logo;

    public enum Tone { Blue, Orange, Green, Red }

    private static (string Bg, string Fg) Colors(Tone tone) => tone switch
    {
        Tone.Orange => ("#FFF3DF", "#A85F00"),
        Tone.Green => ("#E2F5EE", "#127556"),
        Tone.Red => ("#FDECEA", "#B3261E"),
        _ => (SoftBlue, Blue),
    };

    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public static string E(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);
    public static string Money(decimal value) => value.ToString("#,##0", Vi) + "đ";

    /// <summary>Ghép địa chỉ website với đường dẫn trong site.</summary>
    public static string Url(MailOptions o, string path) => o.SiteUrl.TrimEnd('/') + "/" + path.TrimStart('/');

    /// <summary>
    /// Trang thư hoàn chỉnh. <paramref name="rows"/> là các hàng <c>&lt;tr&gt;</c> nằm trong thẻ trắng (dựng bằng
    /// <see cref="Hero"/>, <see cref="Section"/>…). <paramref name="preheader"/> là dòng xem trước hiện cạnh tiêu đề
    /// trong hộp thư; <paramref name="footerNote"/> giải thích vì sao khách nhận thư này.
    /// </summary>
    public static string Page(MailOptions o, string title, string preheader, string rows, string footerNote)
    {
        var site = E(o.SiteUrl.TrimEnd('/'));
        // Đệm sau dòng xem trước để hộp thư không kéo chữ trong thân thư lên nối tiếp.
        var filler = string.Concat(Enumerable.Repeat("&#847;&zwnj;&nbsp;", 40));
        return $$"""
            <!DOCTYPE html>
            <html lang="vi">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <meta name="x-apple-disable-message-reformatting">
            <meta name="color-scheme" content="light">
            <meta name="supported-color-schemes" content="light">
            <title>{{E(title)}}</title>
            <style>
              body{margin:0;padding:0;-webkit-text-size-adjust:100%;-ms-text-size-adjust:100%}
              img{border:0;outline:none;text-decoration:none;-ms-interpolation-mode:bicubic}
              a{color:{{Blue}}}
              @media only screen and (max-width:620px){
                .px{padding-left:20px!important;padding-right:20px!important}
                .h1{font-size:23px!important;line-height:30px!important}
                .col{display:block!important;width:100%!important;max-width:100%!important}
                .gap{padding:0 0 10px 0!important}
                .hide-sm{display:none!important}
                .full{width:100%!important;height:auto!important}
              }
            </style>
            </head>
            <body style="margin:0;padding:0;background:{{Bg}}">
            <!--hidden--><div style="display:none;font-size:1px;line-height:1px;max-height:0;max-width:0;opacity:0;overflow:hidden;mso-hide:all">{{E(preheader)}}{{filler}}</div><!--/hidden-->
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background:{{Bg}}">
            <tr><td align="center" style="padding:28px 12px 36px">
            <table role="presentation" width="600" cellpadding="0" cellspacing="0" border="0" style="width:100%;max-width:600px">
              <tr><td style="padding:0 6px 18px">
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr>
                  <td width="56" style="width:56px"><a href="{{site}}" style="text-decoration:none"><img src="cid:{{LogoCid}}" width="56" height="56" alt="ichiE Shop" style="display:block;width:56px;height:56px;border-radius:14px;border:1px solid {{Line}};background:#FFFFFF"></a></td>
                  <td style="padding-left:12px;font-family:{{Font}}">
                    <div style="font-size:19px;line-height:24px;font-weight:800;color:{{BlueDark}}">ichiE Shop</div>
                    <div style="font-size:12px;line-height:18px;color:{{Muted}}">Gundam · Figure · Tokusatsu chính hãng</div>
                  </td>
                  <td align="right" class="hide-sm" style="font-family:{{Font}};font-size:13px;white-space:nowrap"><a href="{{site}}/Products" style="color:{{Blue}};text-decoration:none;font-weight:700">Ghé cửa hàng &rarr;</a></td>
                </tr></table>
              </td></tr>
              <tr><td style="background:#FFFFFF;border:1px solid {{Line}};border-radius:20px">
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
                  <tr><td style="height:6px;line-height:6px;font-size:0;border-radius:20px 20px 0 0;background:{{Blue}};background-image:linear-gradient(90deg,{{BlueDark}},{{BlueLight}} 55%,{{Orange}})">&nbsp;</td></tr>
            {{rows}}
                  <tr><td style="height:16px;line-height:16px;font-size:0">&nbsp;</td></tr>
                </table>
              </td></tr>
            {{Help(o)}}
              <tr><td align="center" style="padding:18px 16px 0;font-family:{{Font}};font-size:12px;line-height:19px;color:{{Faint}}">
                {{footerNote}}<br>&copy; {{DateTime.UtcNow.Year}} ichiE Shop · Hobby &amp; Collectibles Vietnam
              </td></tr>
            </table>
            </td></tr>
            </table>
            </body>
            </html>
            """;
    }

    private static string Help(MailOptions o)
    {
        var email = string.IsNullOrWhiteSpace(o.SupportEmail) ? AddressOf(o.From) : o.SupportEmail.Trim();
        var parts = new List<string> { "trả lời thư này" };
        if (!string.IsNullOrWhiteSpace(o.Hotline))
            parts.Add($"""gọi <a href="tel:{E(new string(o.Hotline.Where(char.IsDigit).ToArray()))}" style="color:{Blue};font-weight:700;text-decoration:none">{E(o.Hotline)}</a>""");
        if (!string.IsNullOrWhiteSpace(email))
            parts.Add($"""email <a href="mailto:{E(email)}" style="color:{Blue};font-weight:700;text-decoration:none">{E(email)}</a>""");
        var how = parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " hoặc " + parts[^1];
        return $"""
              <tr><td style="padding:16px 0 0">
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background:#FFFFFF;border:1px solid {Line};border-radius:16px"><tr>
                  <td style="padding:15px 20px;font-family:{Font};font-size:13px;line-height:20px;color:{Muted}"><b style="color:{Ink}">Cần hỗ trợ?</b> Cứ {how} — shop phản hồi trong giờ làm việc 9:00–21:00 mỗi ngày.</td>
                </tr></table>
              </td></tr>
            """;
    }

    /// <summary>Lấy địa chỉ trong chuỗi dạng <c>Tên &lt;địa-chỉ&gt;</c>.</summary>
    public static string AddressOf(string from)
    {
        var lt = from.LastIndexOf('<');
        var gt = from.LastIndexOf('>');
        return lt >= 0 && gt > lt ? from[(lt + 1)..gt].Trim() : from.Trim();
    }

    // ───────────────────────── Thành phần ─────────────────────────

    /// <summary>Một hàng nội dung trong thẻ trắng, lề trái phải 32px (20px trên điện thoại).</summary>
    public static string Section(string inner, int top = 0, int bottom = 0) =>
        $"""      <tr><td class="px" style="padding:{top}px 32px {bottom}px;font-family:{Font};color:{Ink}">{inner}</td></tr>""" + "\n";

    /// <summary>Phần mở đầu: nhãn trạng thái + tiêu đề lớn + đoạn dẫn.</summary>
    public static string Hero(string? pill, string title, string leadHtml) => Section(
        (pill ?? string.Empty) +
        $"""<h1 class="h1" style="margin:{(pill is null ? 0 : 14)}px 0 8px;font-family:{Font};font-size:26px;line-height:33px;font-weight:800;color:{Ink}">{E(title)}</h1>""" +
        $"""<p style="margin:0;font-size:15px;line-height:24px;color:{Muted}">{leadHtml}</p>""", 28, 4);

    public static string Pill(string text, Tone tone = Tone.Blue)
    {
        var (bg, fg) = Colors(tone);
        return $"""<span style="display:inline-block;padding:6px 12px;border-radius:999px;background:{bg};color:{fg};font-family:{Font};font-size:12px;line-height:14px;font-weight:800;letter-spacing:.6px;text-transform:uppercase">{E(text)}</span>""";
    }

    /// <summary>Tiêu đề nhỏ của một khối (vd "SẢN PHẨM (2)").</summary>
    public static string Label(string text) =>
        $"""<div style="font-size:12px;line-height:16px;font-weight:800;letter-spacing:.8px;text-transform:uppercase;color:{Faint};margin:0 0 10px">{E(text)}</div>""";

    /// <summary>Nút bấm chắc chắn hiện đúng trên mọi ứng dụng thư (nền đặt ở ô bảng, không dựa vào CSS của thẻ a).</summary>
    public static string Button(string text, string url, Tone tone = Tone.Blue)
    {
        var bg = tone switch { Tone.Orange => "#E08A12", Tone.Green => Green, Tone.Red => Red, _ => Blue };
        return $"""<table role="presentation" cellpadding="0" cellspacing="0" border="0" align="center" style="margin:0 auto"><tr><td align="center" style="border-radius:12px;background:{bg}"><a href="{E(url)}" style="display:inline-block;padding:14px 30px;font-family:{Font};font-size:15px;line-height:20px;font-weight:800;color:#FFFFFF;text-decoration:none;border-radius:12px">{E(text)}</a></td></tr></table>""";
    }

    /// <summary>Khung thông báo có màu (lưu ý, cảnh báo, hủy đơn…).</summary>
    public static string Notice(string html, Tone tone = Tone.Blue)
    {
        var (bg, fg) = Colors(tone);
        return $"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td style="background:{bg};border-radius:14px;padding:14px 16px;font-family:{Font};font-size:14px;line-height:22px;color:{fg}">{html}</td></tr></table>""";
    }

    /// <summary>Các ô thông tin ngắn xếp ngang (xếp dọc trên điện thoại).</summary>
    public static string InfoGrid(params (string Label, string ValueHtml)[] cells)
    {
        var width = 100 / Math.Max(1, cells.Length);
        var sb = new StringBuilder("""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr>""");
        for (var i = 0; i < cells.Length; i++)
        {
            var pad = i == cells.Length - 1 ? "0" : "0 8px 0 0";
            sb.Append($"""<td class="col gap" width="{width}%" valign="top" style="padding:{pad}"><table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td style="background:{Bg};border-radius:12px;padding:12px 14px;font-family:{Font}"><div style="font-size:11px;line-height:14px;font-weight:800;letter-spacing:.6px;text-transform:uppercase;color:{Faint}">{E(cells[i].Label)}</div><div style="margin-top:4px;font-size:14px;line-height:20px;font-weight:700;color:{Ink}">{cells[i].ValueHtml}</div></td></tr></table></td>""");
        }
        return sb.Append("</tr></table>").ToString();
    }

    /// <summary>
    /// Thanh tiến trình nhiều bước (vd Đặt hàng → Xác nhận → Đang giao → Hoàn tất). <paramref name="reached"/> là chỉ số
    /// bước đã tới (0 = bước đầu).
    /// </summary>
    public static string Steps(IReadOnlyList<string> labels, int reached)
    {
        var sb = new StringBuilder("""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr>""");
        var w = 100 / labels.Count;
        for (var i = 0; i < labels.Count; i++)
        {
            var done = i <= reached;
            var dot = done
                ? $"""<td width="26" height="26" align="center" style="width:26px;height:26px;border-radius:13px;background:{Blue};color:#FFFFFF;font-family:{Font};font-size:13px;font-weight:800;line-height:26px">&#10003;</td>"""
                : $"""<td width="24" height="24" align="center" style="width:24px;height:24px;border-radius:13px;border:1px solid {Line};background:#FFFFFF;color:{Faint};font-family:{Font};font-size:12px;font-weight:800;line-height:24px">{i + 1}</td>""";
            var bar = (i < reached ? Blue : Line);
            sb.Append($"""<td width="{w}%" valign="top" style="padding:0"><table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr>{dot}<td style="padding:0 0 0 6px"><div style="height:3px;line-height:3px;font-size:0;border-radius:2px;background:{(i == labels.Count - 1 ? "transparent" : bar)}">&nbsp;</div></td></tr></table><div style="margin-top:7px;font-family:{Font};font-size:12px;line-height:16px;font-weight:{(done ? 800 : 600)};color:{(done ? Blue : Faint)}">{E(labels[i])}</div></td>""");
        }
        return sb.Append("</tr></table>").ToString();
    }

    /// <summary>Ảnh vuông bo góc. <paramref name="src"/> null thì hiện ô trống cùng cỡ.</summary>
    public static string Thumb(string? src, string alt, int size = 72) => src is null
        ? $"""<div style="width:{size}px;height:{size}px;border-radius:12px;background:{Bg};border:1px solid {Line}"></div>"""
        : $"""<img src="{E(src)}" width="{size}" height="{size}" alt="{E(alt)}" style="display:block;width:{size}px;height:{size}px;border-radius:12px;border:1px solid {Line};object-fit:cover;background:{Bg}">""";

    /// <summary>Một dòng sản phẩm trong đơn: ảnh, tên + mô tả phụ, số tiền bên phải.</summary>
    public static string ProductRow(string? imageSrc, string name, string detailHtml, string amountHtml, bool last = false) =>
        $"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="border-bottom:{(last ? "0" : $"1px solid {Line}")}"><tr><td width="72" valign="top" style="width:72px;padding:12px 0">{Thumb(imageSrc, name)}</td><td valign="top" style="padding:12px 12px 12px 14px;font-family:{Font}"><div style="font-size:15px;line-height:21px;font-weight:700;color:{Ink}">{E(name)}</div><div style="margin-top:3px;font-size:13px;line-height:19px;color:{Muted}">{detailHtml}</div></td><td valign="top" align="right" style="padding:12px 0;font-family:{Font};font-size:15px;line-height:21px;font-weight:800;color:{Ink};white-space:nowrap">{amountHtml}</td></tr></table>""";

    /// <summary>Bảng cộng tiền (dòng cuối là tổng, chữ to màu xanh).</summary>
    public static string Totals(IReadOnlyList<(string Label, string Value)> lines, string totalLabel, string totalValue)
    {
        var sb = new StringBuilder($"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background:{Bg};border-radius:14px"><tr><td style="padding:14px 16px"><table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">""");
        foreach (var (label, value) in lines)
            sb.Append($"""<tr><td style="padding:3px 0;font-family:{Font};font-size:14px;line-height:20px;color:{Muted}">{E(label)}</td><td align="right" style="padding:3px 0;font-family:{Font};font-size:14px;line-height:20px;color:{Ink};white-space:nowrap">{E(value)}</td></tr>""");
        sb.Append($"""<tr><td style="padding:10px 0 0;border-top:1px dashed #CFD9E6;font-family:{Font};font-size:15px;line-height:22px;font-weight:800;color:{Ink}">{E(totalLabel)}</td><td align="right" style="padding:10px 0 0;border-top:1px dashed #CFD9E6;font-family:{Font};font-size:22px;line-height:26px;font-weight:800;color:{Blue};white-space:nowrap">{E(totalValue)}</td></tr>""");
        return sb.Append("</table></td></tr></table>").ToString();
    }

    /// <summary>Khối các cặp "nhãn: giá trị" (vd thông tin giao hàng).</summary>
    public static string Details(IEnumerable<(string Label, string ValueHtml)> rows)
    {
        var sb = new StringBuilder("""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">""");
        foreach (var (label, value) in rows)
            sb.Append($"""<tr><td valign="top" width="110" style="width:110px;padding:4px 0;font-family:{Font};font-size:13px;line-height:20px;color:{Faint}">{E(label)}</td><td valign="top" style="padding:4px 0;font-family:{Font};font-size:14px;line-height:20px;color:{Ink}">{value}</td></tr>""");
        return sb.Append("</table>").ToString();
    }

    public static string Divider(int top = 18, int bottom = 18) => Section(
        $"""<div style="height:1px;line-height:1px;font-size:0;background:{Line}">&nbsp;</div>""", top, bottom);
}
