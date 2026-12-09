using System.Net;
using System.Text.RegularExpressions;

namespace IchiEShop.Mail;

/// <summary>Rút bản chữ thường từ HTML của thư (phần <c>text/plain</c> đi kèm phần HTML).</summary>
public static partial class MailText
{
    public static string FromHtml(string html)
    {
        var s = Head().Replace(html, string.Empty);
        s = Hidden().Replace(s, string.Empty);                       // đoạn xem trước (preheader) ẩn
        s = Link().Replace(s, m =>
        {
            var url = WebUtility.HtmlDecode(m.Groups[1].Value);
            var text = Tag().Replace(m.Groups[2].Value, string.Empty).Trim();
            text = WebUtility.HtmlDecode(text);
            return url.StartsWith("http", StringComparison.OrdinalIgnoreCase) && text != url ? $"{text} ({url})" : text;
        });
        s = Img().Replace(s, string.Empty);
        s = LineBreak().Replace(s, "\n");
        s = CellBreak().Replace(s, "  ");
        s = Tag().Replace(s, string.Empty);
        s = WebUtility.HtmlDecode(s).Replace(' ', ' ').Replace("‌", string.Empty).Replace("͏", string.Empty);

        var lines = s.Split('\n').Select(l => Spaces().Replace(l, " ").Trim());
        var text = string.Join("\n", lines);
        return BlankLines().Replace(text, "\n\n").Trim() + "\n";
    }

    [GeneratedRegex(@"<head[\s\S]*?</head>|<style[\s\S]*?</style>", RegexOptions.IgnoreCase)]
    private static partial Regex Head();

    [GeneratedRegex(@"<!--hidden-->[\s\S]*?<!--/hidden-->", RegexOptions.IgnoreCase)]
    private static partial Regex Hidden();

    [GeneratedRegex(@"<a\b[^>]*\bhref=""([^""]*)""[^>]*>([\s\S]*?)</a>", RegexOptions.IgnoreCase)]
    private static partial Regex Link();

    [GeneratedRegex(@"<img\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Img();

    [GeneratedRegex(@"<br\s*/?>|</(p|div|tr|h[1-6]|li|table)>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreak();

    [GeneratedRegex(@"</td>", RegexOptions.IgnoreCase)]
    private static partial Regex CellBreak();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"[ \t]+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLines();
}
